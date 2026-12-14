using System;
using System.Linq;
using Intent.Engine;
using Intent.Metadata.Models;
using Intent.Modules.Common;
using Intent.Modules.Common.CSharp.Builder;
using Intent.Modules.Common.CSharp.Templates;
using Intent.Modules.Common.CSharp.TypeResolvers;
using Intent.Modules.Common.Templates;
using Intent.Templates;

namespace Intent.Modules.Types.Net.Templates
{
    /// <summary>
    /// The C# interface for an Interface element. Three templates derive from it, one per project an interface's home
    /// designer generates into (Domain, Application, Blazor), so each has its own Codebase Structure role and location.
    /// </summary>
    public abstract class InterfaceTemplateBase : CSharpTemplateBase<IElement>, ICSharpFileBuilderTemplate
    {
        /// <summary>Templates whose types an interface member can be typed as.</summary>
        private static readonly string[] MemberTypeSources =
        {
            "Domain.Entity.Primary",
            "Domain.ValueObject",
            "Domain.DataContract",
            "Domain.Enum",
            "Intent.Application.Dtos.DtoModel",
            "Application.Contract.Enum",
            "Intent.Application.Dtos.ContractEnumModel",
            "Intent.Eventing.Contracts.IntegrationEventDto",
            "Intent.Eventing.Contracts.IntegrationEventEnum",
            "Intent.Blazor.HttpClients.DtoContract",
            "Intent.Blazor.HttpClients.EnumContract",
            "Intent.Blazor.Templates.Client.ModelDefinitionTemplate",
        };

        /// <param name="isCopy">
        /// True for a copy of an interface in a project that can't see its home. A copy is named by the interface's
        /// package as well as its folders, so copies from different packages don't collide.
        /// </param>
        protected InterfaceTemplateBase(string templateId, IOutputTarget outputTarget, IElement model, bool isCopy)
            : base(templateId, outputTarget, model)
        {
            IsCopy = isCopy;
            CSharpFile = CreateFile();
        }

        public CSharpFile CSharpFile { get; }

        /// <summary>True when this instance is a copy of an interface whose home is another project or application.</summary>
        public bool IsCopy { get; }

        /// <summary>
        /// A copy shares its model with the home instance, so the default <c>TemplateId#ModelId</c> would collide when
        /// both are in the same application. A copy's id adds its output target, of which it has exactly one per copy.
        /// </summary>
        public override string? GetCorrelationId()
        {
            return IsCopy ? $"{Id}#{Model.Id}#{OutputTarget.Id}" : base.GetCorrelationId();
        }

        protected override CSharpFileConfig DefineFileConfig()
        {
            return CSharpFile.GetConfig();
        }

        public override string TransformText()
        {
            return CSharpFile.ToString();
        }

        private CSharpFile CreateFile()
        {
            foreach (var templateId in InterfacePlacement.TemplateIds)
            {
                AddTypeSource(templateId);
            }

            foreach (var typeSource in MemberTypeSources)
            {
                AddTypeSource(typeSource);
            }

            // A plain collection member is ICollection<T> wherever the interface lives (user decision, 2026-12-14). A member
            // typed with this module's IEnumerable<T> or List<T> Type-Definition is generated as that type instead.
            SetDefaultCollectionFormatter(CSharpCollectionFormatter.CreateICollection());

            var pathParts = (IsCopy ? CopyPackageParts() : Array.Empty<string>())
                .Concat(Model.FolderNames())
                .Select(x => x.ToPascalCase())
                .ToArray();

            var file = new CSharpFile(this.GetNamespace(pathParts), this.GetFolderPath(pathParts))
                .AddInterface(Model.Name.ToPascalCase(), @interface => @interface.RepresentsModel(Model));

            file.OnBuild(f =>
            {
                var @interface = f.Interfaces.First();
                if (!string.IsNullOrWhiteSpace(Model.Comment))
                {
                    @interface.WithComments(Model.Comment.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None).Select(x => $"/// {x}"));
                }

                foreach (var parent in Model.ImplementedInterfaces())
                {
                    @interface.ExtendsInterface(GetInterfaceTypeName(parent));
                }

                foreach (var member in Model.ChildElements)
                {
                    if (member.SpecializationType == "Operation")
                    {
                        AddMethod(@interface, member);
                    }
                    else if (member.TypeReference?.Element != null)
                    {
                        // Get-only, so public, private, protected and init setters all implement it.
                        @interface.AddProperty(GetTypeName(member.TypeReference), member.Name.ToPascalCase(), p =>
                        {
                            p.RepresentsModel(member).WithoutSetter();
                            if (member.IsDefaultImplementation())
                            {
                                // A default interface member: the getter body is the developer's, kept on every run.
                                p.AddAttribute(CSharpIntentManagedAttribute.IgnoreBody());
                                p.Getter.WithBodyImplementation(DefaultBodyPlaceholder(member));
                            }
                        });
                    }
                }
            });

            return file;
        }

        /// <summary>
        /// The package-name parts a copy's namespace and folder start with, less the leading parts that repeat the
        /// application name. A package is usually named after the application (<c>Shop.Services</c>), and a copy in
        /// <c>Shop.Api.Components.Shop.Services</c> would declare a nested <c>Shop</c> namespace that hides the root
        /// one from every file under <c>Shop.Api.Components</c>.
        /// </summary>
        private string[] CopyPackageParts()
        {
            var parts = (Model.Package?.Name ?? string.Empty).Split('.', StringSplitOptions.RemoveEmptyEntries);
            var appParts = (ExecutionContext.GetApplicationConfig()?.Name ?? string.Empty).Split('.', StringSplitOptions.RemoveEmptyEntries);
            var skip = 0;
            while (skip < parts.Length - 1 && skip < appParts.Length && string.Equals(parts[skip], appParts[skip], StringComparison.OrdinalIgnoreCase))
            {
                skip++;
            }

            return parts.Skip(skip).ToArray();
        }

        private void AddMethod(CSharpInterface @interface, IElement operation)
        {
            var returnType = operation.TypeReference?.Element != null ? GetTypeName(operation.TypeReference) : "void";
            @interface.AddMethod(returnType, operation.Name.ToPascalCase(), method =>
            {
                method.RepresentsModel(operation);
                foreach (var parameter in operation.ChildElements.Where(x => x.TypeReference?.Element != null))
                {
                    method.AddParameter(GetTypeName(parameter.TypeReference), parameter.Name.ToCamelCase());
                }

                if (operation.IsDefaultImplementation())
                {
                    // A default interface member: the body is the developer's, kept on every run.
                    method.WithDefaultImplementation();
                    method.AddAttribute(CSharpIntentManagedAttribute.IgnoreBody());
                    method.AddStatement(DefaultBodyPlaceholder(operation));
                }
            });
        }

        /// <summary>
        /// The first body of a default interface member. It compiles for any return type, and the developer replaces it;
        /// the member's IgnoreBody attribute keeps their body on every later run.
        /// </summary>
        private string DefaultBodyPlaceholder(IElement member)
        {
            AddUsing("System");
            return $"throw new NotImplementedException(\"Write the default implementation of {member.Name.ToPascalCase()} here.\");";
        }

        /// <summary>
        /// The C# name of another interface as this project sees it: the copy in this project if there is one,
        /// otherwise the home instance. Adds the project dependency and the using.
        /// </summary>
        public string GetInterfaceTypeName(IElement @interface)
        {
            var instance = FindInterfaceInstance(ExecutionContext, OutputTarget, @interface);
            // No instance: an existing C# interface, resolved through its "C#" stereotype.
            return instance != null ? GetTypeName(instance) ?? @interface.Name.ToPascalCase() : GetTypeName(@interface);
        }

        /// <summary>
        /// The instance of an interface an output target should use: the one in the same project, else the home
        /// instance, else any copy. Searches all three interface templates.
        /// </summary>
        public static ITemplate? FindInterfaceInstance(ISoftwareFactoryExecutionContext context, IOutputTarget outputTarget, IElement @interface)
        {
            var instances = InterfacePlacement.TemplateIds
                .SelectMany(id => context.FindTemplateInstances(id, (Func<ITemplate, bool>)(x => x is InterfaceTemplateBase t && t.Model.Id == @interface.Id)))
                .OfType<InterfaceTemplateBase>()
                .ToArray();
            var projectId = InterfacePlacement.ProjectId(outputTarget);
            return instances.FirstOrDefault(x => InterfacePlacement.ProjectId(x.OutputTarget) == projectId)
                   ?? instances.FirstOrDefault(x => !x.IsCopy)
                   ?? instances.FirstOrDefault();
        }
    }
}
