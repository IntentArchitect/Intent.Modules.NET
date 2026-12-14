using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;

namespace Intent.Modules.Common.DriftEngine.Stacks.TypeScript;

/// <summary>
/// Vue components written in Markdown. <c>unplugin-vue-markdown</c> compiles a <c>.md</c> file into a single-file component
/// (frontmatter, <c>&lt;script setup&gt;</c>, and Markdown rendered as its template), and the Vite config says which files the
/// app uses as components: vue-router's file-based routing routes those in its routes folders when its <c>extensions</c> name
/// <c>.md</c>, and <c>unplugin-vue-components</c> registers those in its folders when its <c>extensions</c> name <c>md</c>
/// (<see cref="Vite.ViteProject.MarkdownFolders"/>). Markdown is also documentation, so it claims only the files in those folders,
/// never a README elsewhere. Each is read as a <c>.vue</c> file is (<see cref="TypeScriptReader.ReadMarkdown"/>): a component
/// named for its file, its scripts read with TypeScript, its Markdown's HTML and components as its markup.
/// </summary>
internal sealed class VueMarkdownLanguage(INodeRunner node) : IClaimingLanguage
{
    internal const string LanguageName = "vue-markdown";

    public string Name => LanguageName;

    public string Title => "Vue components written in Markdown (unplugin-vue-markdown)";

    /// <summary>It reads only the files a Vite config makes components of, which it claims.</summary>
    public bool Reads(string path) => false;

    public bool MayClaim(string path) => path.EndsWith(".md", StringComparison.OrdinalIgnoreCase);

    public IEnumerable<FileClaim> Claim(string root, IReadOnlyList<string> files, CodeGraph graph)
    {
        if (TypeScriptReader.ViteProjectsOf(root, files, graph, node) is not { } projects)
        {
            yield break;
        }

        foreach (var file in files)
        {
            if (projects.For(file) is not { } project)
            {
                continue;
            }

            foreach (var (folder, why) in project.MarkdownFolders())
            {
                var routed = project.Routing?.Folders.Any(x => x.Folder == folder) == true;
                if (file.StartsWith(folder + "/", StringComparison.Ordinal) && (!routed || project.Routing!.PageOf(file) is not null || project.Components?.Folders.Contains(folder) == true))
                {
                    yield return new FileClaim(file, ClaimEvidence.Folder, why);
                    break;
                }
            }
        }
    }

    public void Read(string root, IReadOnlyList<string> files, CodeGraph graph, CancellationToken cancellationToken) =>
        TypeScriptReader.ReadMarkdown(root, files, graph, node, cancellationToken);
}
