using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Intent.Engine;
using Intent.Metadata.Models;
using Intent.Modules.Common;
using Intent.Modules.Common.DriftEngine.FactoryExtensions;
using Intent.Modules.Common.DriftEngine.Reporting;
using Intent.Modules.Common.FileBuilders.MarkdownFileBuilder;
using Intent.Modules.Common.Templates;
using Intent.RoslynWeaver.Attributes;
using Intent.Templates;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.ProjectItemTemplate.Partial", Version = "1.0")]

namespace Intent.Modules.Common.DriftEngine.Templates.ArchitectureGuidance
{
    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public class ArchitectureGuidanceTemplate : MarkdownBaseTemplate<object>, IMarkdownFileBuilderTemplate
    {
        [IntentManaged(Mode.Fully)]
        public const string TemplateId = "Intent.Common.DriftEngine.ArchitectureGuidance";

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public ArchitectureGuidanceTemplate(IOutputTarget outputTarget, object model = null) : base(TemplateId, outputTarget, model)
        {
            // Named for the application, as applications sharing an output folder each have their own rules.
            WithContentHashing = true;
            _content = new Lazy<string>(Write);
            MarkdownFile = new MarkdownFile($"architecture-guidance-{Kebab(ExecutionContext.GetApplicationConfig().Name)}", relativeLocation: "")
                .AfterBuild(file => file.FromMarkdown(_content.Value ?? ""));
        }

        [IntentManaged(Mode.Ignore)]
        private readonly Lazy<string> _content;

        /// <summary>Written while the application has rule elements; a run with none deletes the file.</summary>
        [IntentManaged(Mode.Ignore)]
        public override bool CanRunTemplate() => base.CanRunTemplate() && _content.Value is not null;

        /// <summary>
        /// The guidance, from the Codebase Structure's rule elements and the rule types the run's drift extensions brought
        /// (they register before any template, at <c>OnBeforeTemplateRegistrations</c>).
        /// </summary>
        [IntentManaged(Mode.Ignore)]
        private string Write()
        {
            var config = ExecutionContext.GetApplicationConfig();
            var output = DriftEngineReport.OutputFolder(config);
            var solutionRoot = ExecutionContext.GetSolutionConfig().SolutionRootLocation;
            return Extensions.ArchitectureGuidance.Write(
                config.Name,
                DriftEngineReport.CodebaseStructure(ExecutionContext.MetadataManager, config.Id),
                DriftEngineReport.FolderPaths(ExecutionContext.OutputTargets, output),
                DriftEngineReporter.ExtensionsOf(ExecutionContext.EventDispatcher),
                DriftEngineReport.Shown(solutionRoot, output),
                DriftEngineReport.Shown(solutionRoot, DriftEngineReport.KnownViolationsFolderOf(config)),
                DriftEngineReport.Shown(solutionRoot, DriftEngineReport.DecisionsFolderOf(config)));
        }

        /// <summary>A name as a file name's part: <c>CleanArchitecture.Api</c> is <c>clean-architecture-api</c>.</summary>
        [IntentManaged(Mode.Ignore)]
        private static string Kebab(string name) =>
            Regex.Replace(Regex.Replace(name, "([a-z0-9])([A-Z])", "$1-$2"), "[^A-Za-z0-9]+", "-").Trim('-').ToLowerInvariant();

        [IntentManaged(Mode.Fully)]
        public override IMarkdownFile MarkdownFile { get; }

        [IntentManaged(Mode.Fully)]
        public override ITemplateFileConfig GetTemplateFileConfig() => MarkdownFile.GetConfig();

    }
}