using System.Xml;
using System.Xml.Linq;
using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;

namespace Intent.Modules.Common.DriftEngine.Stacks.Ecosystems;

/// <summary>
/// NuGet's package files: the packages and projects each declares, where it is written.
/// <list type="bullet">
/// <item>A project file (<c>.csproj</c>, <c>.fsproj</c>, <c>.vbproj</c>): its <c>&lt;PackageReference Include&gt;</c> items and
/// its <c>&lt;ProjectReference&gt;</c> items, a project.</item>
/// <item><c>Directory.Build.props</c> and <c>Directory.Build.targets</c>: their <c>&lt;PackageReference Include&gt;</c> items,
/// which every project below takes.</item>
/// <item><c>Directory.Packages.props</c>: its <c>&lt;GlobalPackageReference&gt;</c> items. Its <c>&lt;PackageVersion&gt;</c>
/// items only version what a project references, as a package's version.</item>
/// <item><c>packages.config</c>: its <c>&lt;package&gt;</c> entries.</item>
/// </list>
/// A package's version is its own (<c>Version</c>, or <c>VersionOverride</c>), else central package management's: the
/// nearest <c>Directory.Packages.props</c> in its folder or above, as MSBuild finds it.
/// </summary>
public sealed class NuGetPackages : IPackageFiles
{
    private static readonly string[] ProjectExtensions = [".csproj", ".fsproj", ".vbproj"];

    private static readonly string[] Names = ["Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props", "packages.config"];

    public string Name => "NuGet";

    public bool Reads(string path) =>
        ProjectExtensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase) || Names.Contains(Path.GetFileName(path), StringComparer.OrdinalIgnoreCase);

    public void Read(string root, IReadOnlyList<string> files, CodeGraph graph)
    {
        foreach (var file in files)
        {
            try
            {
                graph.Dependencies[file] = Declared(root, file);
            }
            catch (Exception e) when (e is XmlException or IOException or UnauthorizedAccessException)
            {
                graph.Failures.Add((file, e.Message));
            }
        }
    }

    private static List<DependencyNode> Declared(string root, string file)
    {
        var document = XDocument.Load(Path.Combine(root, file), LoadOptions.SetLineInfo);
        var name = Path.GetFileName(file);
        var folder = PackageFile.FolderOf(file);
        var dependencies = new List<DependencyNode>();
        if (name.Equals("packages.config", StringComparison.OrdinalIgnoreCase))
        {
            foreach (var package in document.Descendants().Where(x => x.Name.LocalName == "package"))
            {
                if (package.Attribute("id")?.Value.Trim() is { Length: > 0 } id)
                {
                    dependencies.Add(new DependencyNode("package", id, package.Attribute("version")?.Value.Trim(), At(file, package)));
                }
            }

            return dependencies;
        }

        IReadOnlyDictionary<string, string>? central = null;
        foreach (var element in document.Descendants().Where(x => x.Name.LocalName is "PackageReference" or "GlobalPackageReference" or "ProjectReference"))
        {
            if (element.Attribute("Include")?.Value.Trim() is not { Length: > 0 } include)
            {
                continue;
            }

            if (element.Name.LocalName == "ProjectReference")
            {
                dependencies.Add(new DependencyNode("project", PackageFile.Resolve(root, folder, include), null, At(file, element)));
                continue;
            }

            var version = element.Attribute("Version")?.Value ?? element.Elements().FirstOrDefault(x => x.Name.LocalName == "Version")?.Value
                ?? element.Attribute("VersionOverride")?.Value;
            version ??= (central ??= CentralVersions(Path.GetDirectoryName(Path.GetFullPath(Path.Combine(root, file))))).GetValueOrDefault(include);
            dependencies.Add(new DependencyNode("package", include, version?.Trim(), At(file, element)));
        }

        return dependencies;
    }

    private static Span At(string file, XElement element) =>
        new(file, ((IXmlLineInfo)element).HasLineInfo() ? ((IXmlLineInfo)element).LineNumber : 1);

    /// <summary>
    /// The package versions central package management sets for a project: the <c>&lt;PackageVersion&gt;</c> items of the
    /// nearest Directory.Packages.props in its folder or above, as MSBuild finds it. None when there is none, or it won't parse.
    /// </summary>
    private static IReadOnlyDictionary<string, string> CentralVersions(string? folder)
    {
        for (var current = folder; current is not null; current = Path.GetDirectoryName(current))
        {
            var file = Path.Combine(current, "Directory.Packages.props");
            if (!File.Exists(file))
            {
                continue;
            }

            try
            {
                return XDocument.Load(file).Descendants().Where(x => x.Name.LocalName == "PackageVersion")
                    .Select(x => (Include: x.Attribute("Include")?.Value.Trim(), Version: x.Attribute("Version")?.Value.Trim()))
                    .Where(x => !string.IsNullOrEmpty(x.Include) && !string.IsNullOrEmpty(x.Version))
                    .GroupBy(x => x.Include!, StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(x => x.Key, x => x.Last().Version!, StringComparer.OrdinalIgnoreCase);
            }
            catch (Exception e) when (e is XmlException or IOException or UnauthorizedAccessException)
            {
                return new Dictionary<string, string>();
            }
        }

        return new Dictionary<string, string>();
    }
}
