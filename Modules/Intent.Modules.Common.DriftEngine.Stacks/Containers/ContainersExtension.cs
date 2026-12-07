using Intent.Modules.Common.DriftEngine.Extensions;

namespace Intent.Modules.Common.DriftEngine.Stacks.Containers;

/// <summary>
/// Containers, in whichever language: the files Docker and Docker Compose build and run an application from, which an IDE's
/// container support writes beside a project. No designer states them, so they are tool files.
/// </summary>
public sealed class ContainersExtension : IDriftExtension
{
    public string Id => "intent.containers";

    public IEnumerable<string> ToolFiles =>
    [
        "**/Dockerfile", "**/Dockerfile.*", "**/*.Dockerfile", "**/docker-compose.yml", "**/docker-compose.*.yml",
        "**/docker-compose.yaml", "**/docker-compose.*.yaml", "**/compose.yml", "**/compose.yaml", "**/*.dcproj"
    ];
}
