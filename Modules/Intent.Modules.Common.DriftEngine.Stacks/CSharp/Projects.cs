using Intent.Metadata.Models;
using Intent.Modules.Common.DriftEngine.Extensions;
using Intent.Modules.Common.DriftEngine.Packs;

namespace Intent.Modules.Common.DriftEngine.Stacks.CSharp;

/// <summary>
/// The C# projects the Codebase Structure models, against the project files the code has (user decisions, 2026-12-04): a
/// modelled project with no project file is drift (<c>project.exists</c>), and so is a project file in scope that no modelled
/// project is named for (<c>csharp/unmodelled.project</c>), such as one added by hand. Only where the Codebase Structure models
/// C# projects, as it does where it mirrors the solution. What a project file says is the Software Factory's, which writes it
/// from the model, so only that the project is there is checked.
/// </summary>
/// <summary>The Codebase Structure's C# projects against the project files under the output folder (<see cref="Projects"/>).</summary>
public sealed class ProjectsExtension : IDriftExtension
{
    public string Id => "intent.projects";

    public IReadOnlyCollection<string> ReadsLanguages { get; } = ["csharp"];

    public IEnumerable<KindDefinition> Kinds => [new KindDefinition(Projects.Kind, "project", ValueType: "presence", Comparer: "presence", Existence: true)];

    public IEnumerable<IClaimSource> ClaimSources => [new ProjectExistsSource()];

    public IEnumerable<IClaimReader> ClaimReaders => [new ProjectExistsReader()];

    public IEnumerable<IDriftRule> Rules => [new UnmodelledProjects()];

    public IEnumerable<ModelFeature> Reads => [new ModelFeature(Projects.Designer, Element: Projects.ElementType)];

    /// <summary>
    /// What a C# Project says about its project file, which Intent.VisualStudio.Projects writes from the model: a difference is
    /// a pending Software Factory change, already visible. Reading the project makes the engine ask about each of these.
    /// </summary>
    public IEnumerable<ModelFeature> NonClaims =>
    [
        new ModelFeature(Projects.Designer, Stereotype: ".NET Settings", Reason: Projects.WrittenFromModel),
        new ModelFeature(Projects.Designer, Stereotype: "C# Project Options", Reason: Projects.WrittenFromModel),
        new ModelFeature(Projects.Designer, Stereotype: "Launch Settings", Reason: Projects.WrittenFromModel),
        new ModelFeature(Projects.Designer, Stereotype: "Service Fabric Settings", Reason: Projects.WrittenFromModel),
        new ModelFeature(Projects.Designer, Association: "Project Reference", Reason: Projects.WrittenFromModel)
    ];
}

internal static class Projects
{
    public const string Kind = "project.exists";

    public const string UnmodelledRule = "csharp/unmodelled.project";

    public const string Designer = "Codebase Structure";

    public const string ElementType = "C# Project (.NET)";

    public const string WrittenFromModel = "The Software Factory writes the project file from it.";

    public static bool IsProjectFile(string path) => path.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase);

    /// <summary>The project file a modelled project is: its name, as Visual Studio names it.</summary>
    public static string FileName(IElement project) => project.Name + ".csproj";
}

/// <summary>Each C# Project the Codebase Structure models claims its project file exists.</summary>
internal sealed class ProjectExistsSource : IClaimSource
{
    public IEnumerable<ClaimSpec> Claims(ModelContext model) =>
        model.Elements(Projects.Designer, Projects.ElementType).Select(x => new ClaimSpec
        {
            Designer = Projects.Designer,
            Element = x,
            Kind = Projects.Kind,
            Expected = "present",
            Source = "the Codebase Structure's C# Project"
        });
}

/// <summary>
/// The project file named for the element, among every file walked, whatever the Drift Scope says: that a file exists isn't
/// reading its code, so a test project the scope leaves out is still there (guardrails plan, decision 3). The walk takes in
/// each project's folder wherever it sits, so a project beside the output folder is found there. Of several, the one the
/// scope reads; missing when there is none.
/// </summary>
internal sealed class ProjectExistsReader : IClaimReader
{
    public IReadOnlyCollection<string> Kinds => [Projects.Kind];

    public IReadOnlyCollection<string> KindsWithoutMember => [Projects.Kind];

    public ClaimReading? Read(ClaimContext context)
    {
        var name = Projects.FileName(context.Element);
        var files = context.Scope.Files.Where(x => string.Equals(Path.GetFileName(x), name, StringComparison.OrdinalIgnoreCase)).ToList();
        if (files.Count > 1 && files.Where(context.Scope.Includes).ToList() is { Count: > 0 } read)
        {
            files = read;
        }

        return files.Count switch
        {
            0 => ClaimReading.Missing("the code", $"a project file named `{name}`"),
            1 => ClaimReading.Found(files[0], new Span(files[0], 1)),
            _ => ClaimReading.CantVerify("ambiguous", $"{files.Count} project files are named `{name}`", candidates: files.Select(x => new Span(x, 1)).ToList())
        };
    }
}

/// <summary>A project file in scope that no C# Project of the Codebase Structure is named for.</summary>
internal sealed class UnmodelledProjects : IDriftRule
{
    public string Id => Projects.UnmodelledRule;

    public IEnumerable<Finding> Check(RuleContext context)
    {
        var modelled = context.Model.Elements(Projects.Designer, Projects.ElementType);
        if (modelled.Count == 0)
        {
            yield break;
        }

        var names = modelled.Select(Projects.FileName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var file in context.Scope.Files.Where(x => Projects.IsProjectFile(x) && context.Scope.Checks(x) && !names.Contains(Path.GetFileName(x))))
        {
            yield return new Finding(Id, Projects.Designer, "ModelCode", "error",
                $"`{file}` is a project the Codebase Structure doesn't model. Add it as a C# Project, or take it out of the Drift Scope with a reason.",
                new Anchor(File: file, Line: 1));
        }
    }
}
