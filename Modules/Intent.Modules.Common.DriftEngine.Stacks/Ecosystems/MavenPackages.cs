using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;

namespace Intent.Modules.Common.DriftEngine.Stacks.Ecosystems;

/// <summary>
/// Maven's package files, <c>pom.xml</c>: the <c>&lt;dependency&gt;</c> entries of its <c>&lt;dependencies&gt;</c> and its
/// profiles', every scope, each as <c>groupId:artifactId</c> where it is written, and a BOM a
/// <c>&lt;dependencyManagement&gt;</c> imports (<c>&lt;scope&gt;import&lt;/scope&gt;</c>). The rest of
/// <c>&lt;dependencyManagement&gt;</c> only versions what a dependency names, and build plugins are tools, so neither is
/// read. A version resolves through the pom's properties and its parents' (the <c>&lt;relativePath&gt;</c>, by default
/// <c>../pom.xml</c>), and a dependency with none takes the managed version. An entry is a project where another pom under
/// the folder read is that <c>groupId:artifactId</c> (a sibling module).
/// </summary>
public sealed partial class MavenPackages : IPackageFiles
{
    public string Name => "Maven";

    public bool Reads(string path) => Path.GetFileName(path).Equals("pom.xml", StringComparison.OrdinalIgnoreCase);

    public void Read(string root, IReadOnlyList<string> files, CodeGraph graph)
    {
        var poms = new Dictionary<string, Pom?>(StringComparer.Ordinal);
        Pom? Load(string path)
        {
            if (poms.TryGetValue(path, out var known))
            {
                return known;
            }

            poms[path] = null;
            var full = Path.Combine(root, path);
            return poms[path] = File.Exists(full) ? new Pom(path, XDocument.Load(full, LoadOptions.SetLineInfo).Root!) : null;
        }

        foreach (var file in files)
        {
            try
            {
                Load(file);
            }
            catch (Exception e) when (e is XmlException or IOException or UnauthorizedAccessException)
            {
                poms.Remove(file);
                graph.Failures.Add((file, e.Message));
            }
        }

        // Each module's coordinates, to the pom that builds it.
        var modules = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var file in files)
        {
            if (poms.GetValueOrDefault(file) is { } pom && pom.ArtifactId is not null)
            {
                modules.TryAdd($"{pom.GroupId ?? pom.ParentGroupId}:{pom.ArtifactId}", file);
            }
        }

        foreach (var file in files)
        {
            if (poms.GetValueOrDefault(file) is not { } pom)
            {
                continue;
            }

            // The pom and its parents, nearest first.
            var chain = new List<Pom> { pom };
            for (var parent = Parent(pom); parent is not null && chain.Count < 10 && !chain.Contains(parent); parent = Parent(parent))
            {
                chain.Add(parent);
            }

            var properties = Properties(chain);
            var managed = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var declaring in Enumerable.Reverse(chain))
            {
                foreach (var dependency in declaring.Managed)
                {
                    if (Coordinates(dependency, properties) is { } key && Child(dependency, "version") is { } version)
                    {
                        managed[key] = Interpolate(version, properties);
                    }
                }
            }

            var dependencies = new List<DependencyNode>();
            foreach (var dependency in pom.Dependencies.Concat(pom.Managed.Where(x => Child(x, "scope") == "import")))
            {
                if (Coordinates(dependency, properties) is not { } key)
                {
                    continue;
                }

                var at = new Span(file, ((IXmlLineInfo)dependency).HasLineInfo() ? ((IXmlLineInfo)dependency).LineNumber : 1);
                if (modules.TryGetValue(key, out var module) && module != file)
                {
                    dependencies.Add(new DependencyNode("project", module, null, at));
                    continue;
                }

                var version = Child(dependency, "version") is { } written ? Interpolate(written, properties) : managed.GetValueOrDefault(key);
                dependencies.Add(new DependencyNode("package", key, version, at));
            }

            graph.Dependencies[file] = dependencies;
        }

        Pom? Parent(Pom pom)
        {
            if (pom.ParentPath is not { } relative)
            {
                return null;
            }

            var path = PackageFile.Resolve(root, PackageFile.FolderOf(pom.Path), relative);
            path = path.EndsWith(".xml", StringComparison.OrdinalIgnoreCase) ? path : $"{path}/pom.xml";
            try
            {
                return path.StartsWith("..", StringComparison.Ordinal) ? null : Load(path);
            }
            catch (Exception e) when (e is XmlException or IOException or UnauthorizedAccessException)
            {
                // A parent that won't parse versions nothing.
                return null;
            }
        }
    }

    /// <summary>The properties a pom's values name, its own over its parents', with the project's own coordinates.</summary>
    private static Dictionary<string, string> Properties(IReadOnlyList<Pom> chain)
    {
        var properties = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var pom in Enumerable.Reverse(chain))
        {
            foreach (var property in pom.Properties)
            {
                properties[property.Key] = property.Value;
            }
        }

        var self = chain[0];
        var version = self.Version ?? self.ParentVersion;
        foreach (var (name, value) in new[] { ("project.version", version), ("pom.version", version), ("version", version), ("project.groupId", self.GroupId ?? self.ParentGroupId),
                     ("project.artifactId", self.ArtifactId), ("project.parent.version", self.ParentVersion), ("project.parent.groupId", self.ParentGroupId) })
        {
            if (value is not null)
            {
                properties.TryAdd(name, value);
            }
        }

        return properties;
    }

    private static string? Coordinates(XElement dependency, IReadOnlyDictionary<string, string> properties) =>
        Child(dependency, "groupId") is { } group && Child(dependency, "artifactId") is { } artifact
            ? $"{Interpolate(group, properties)}:{Interpolate(artifact, properties)}"
            : null;

    /// <summary>A value with its <c>${property}</c> references replaced, as far as the properties say; one they don't name stays.</summary>
    private static string Interpolate(string value, IReadOnlyDictionary<string, string> properties)
    {
        for (var round = 0; round < 5 && value.Contains("${", StringComparison.Ordinal); round++)
        {
            var next = PropertyReference().Replace(value, m => properties.TryGetValue(m.Groups[1].Value, out var v) ? v : m.Value);
            if (next == value)
            {
                break;
            }

            value = next;
        }

        return value;
    }

    private static string? Child(XElement element, string name) =>
        element.Elements().FirstOrDefault(x => x.Name.LocalName == name)?.Value.Trim() is { Length: > 0 } value ? value : null;

    [GeneratedRegex(@"\$\{([^}]+)\}")]
    private static partial Regex PropertyReference();

    private sealed class Pom
    {
        public Pom(string path, XElement project)
        {
            Path = path;
            GroupId = Child(project, "groupId");
            ArtifactId = Child(project, "artifactId");
            Version = Child(project, "version");
            var parent = Elements(project, "parent").FirstOrDefault();
            if (parent is not null)
            {
                ParentGroupId = Child(parent, "groupId");
                ParentVersion = Child(parent, "version");
                var relative = parent.Elements().FirstOrDefault(x => x.Name.LocalName == "relativePath");
                ParentPath = relative is null ? "../pom.xml" : relative.Value.Trim() is { Length: > 0 } written ? written : null;
            }

            Properties = Elements(project, "properties").SelectMany(x => x.Elements())
                .GroupBy(x => x.Name.LocalName, StringComparer.Ordinal).ToDictionary(x => x.Key, x => x.Last().Value.Trim(), StringComparer.Ordinal);
            Dependencies = Elements(project, "dependencies").Concat(Elements(project, "profiles").SelectMany(x => Elements(x, "profile")).SelectMany(x => Elements(x, "dependencies")))
                .SelectMany(x => Elements(x, "dependency")).ToList();
            Managed = Elements(project, "dependencyManagement").SelectMany(x => Elements(x, "dependencies")).SelectMany(x => Elements(x, "dependency")).ToList();
        }

        public string Path { get; }

        public string? GroupId { get; }

        public string? ArtifactId { get; }

        public string? Version { get; }

        public string? ParentGroupId { get; }

        public string? ParentVersion { get; }

        /// <summary>The parent's pom, relative to this one's folder; null where it names none on disk (an empty relativePath).</summary>
        public string? ParentPath { get; }

        public IReadOnlyDictionary<string, string> Properties { get; }

        public IReadOnlyList<XElement> Dependencies { get; }

        public IReadOnlyList<XElement> Managed { get; }

        private static IEnumerable<XElement> Elements(XElement element, string name) => element.Elements().Where(x => x.Name.LocalName == name);
    }
}
