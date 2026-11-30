using System;
using System.Collections.Generic;
using Intent.Engine;
using Intent.Modules.Common;
using Intent.Modules.Common.CSharp.Builder;
using Intent.Modules.Common.CSharp.Templates;
using Intent.Modules.Common.Templates;
using Intent.RoslynWeaver.Attributes;
using Intent.Templates;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.CSharp.Templates.CSharpTemplatePartial", Version = "1.0")]

namespace Intent.Modules.AspNetCore.DistributedCaching.Templates.DistributedCacheWithUnitOfWorkInterface
{
    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public partial class DistributedCacheWithUnitOfWorkInterfaceTemplate : CSharpTemplateBase<object>, ICSharpFileBuilderTemplate
    {
        public const string TemplateId = "Intent.AspNetCore.DistributedCaching.DistributedCacheWithUnitOfWorkInterface";

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public DistributedCacheWithUnitOfWorkInterfaceTemplate(IOutputTarget outputTarget, object model = null) : base(TemplateId, outputTarget, model)
        {
            AddNugetDependency(NugetPackages.MicrosoftExtensionsCachingAbstractions(OutputTarget));

            CSharpFile = new CSharpFile(this.GetNamespace(), this.GetFolderPath())
                .AddUsing("System")
                .AddUsing("System.Threading")
                .AddUsing("System.Threading.Tasks")
                .AddUsing("Microsoft.Extensions.Caching.Distributed")
                .AddInterface($"IDistributedCacheWithUnitOfWork", @interface =>
                {
                    @interface.ExtendsInterface("IDistributedCache");
                    @interface.AddMethod("IDisposable", "EnableUnitOfWork", method =>
                    {
                        method.WithComments(new[]
                        {
                            "/// <summary>",
                            "/// Starts a unit of work for the current async flow: until <see cref=\"SaveChangesAsync\"/> is called, writes",
                            "/// (Set, Refresh and Remove) are queued instead of reaching the cache, and reads see the queued values.",
                            "/// Units of work can be nested: a nested one hands its queued writes to the one enclosing it when saved,",
                            "/// and only the outermost one writes them to the cache.",
                            "/// </summary>",
                            "/// <returns>Ends the unit of work when disposed. Writes still queued in it are discarded.</returns>"
                        });
                    });
                    @interface.AddMethod("Task", "SaveChangesAsync", method =>
                    {
                        method.WithComments(new[]
                        {
                            "/// <summary>",
                            "/// Saves the current unit of work. Call it once the work it covers has committed. In the outermost unit of",
                            "/// work this runs every queued write against the cache: it ignores cancellation, and logs a failing write",
                            "/// instead of throwing, so the remaining writes still run. Later writes go to the enclosing unit of work,",
                            "/// or straight to the cache when there is none.",
                            "/// </summary>"
                        });
                        method.AddOptionalCancellationTokenParameter();
                    });
                });
        }

        [IntentManaged(Mode.Fully)]
        public CSharpFile CSharpFile { get; }

        [IntentManaged(Mode.Fully)]
        protected override CSharpFileConfig DefineFileConfig()
        {
            return CSharpFile.GetConfig();
        }

        [IntentManaged(Mode.Fully)]
        public override string TransformText()
        {
            return CSharpFile.ToString();
        }
    }
}