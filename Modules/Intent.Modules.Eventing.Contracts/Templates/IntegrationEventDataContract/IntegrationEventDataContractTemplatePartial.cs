using System;
using System.Collections.Generic;
using System.Linq;
using Intent.Engine;
using Intent.Modules.Common;
using Intent.Modules.Common.CSharp.Builder;
using Intent.Modules.Common.CSharp.Templates;
using Intent.Modules.Common.CSharp.TypeResolvers;
using Intent.Modules.Common.Templates;
using Intent.Modules.Constants;
using Intent.Modules.Eventing.Contracts.Templates.IntegrationEventEnum;
using Intent.RoslynWeaver.Attributes;
using Intent.Templates;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.CSharp.Templates.CSharpTemplatePartial", Version = "1.0")]

namespace Intent.Modules.Eventing.Contracts.Templates.IntegrationEventDataContract
{
    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public partial class IntegrationEventDataContractTemplate : CSharpTemplateBase<Metadata.Models.IElement>, ICSharpFileBuilderTemplate
    {
        public const string TemplateId = "Intent.Eventing.Contracts.IntegrationEventDataContract";

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public IntegrationEventDataContractTemplate(IOutputTarget outputTarget, Metadata.Models.IElement model = null) : base(TemplateId, outputTarget, model)
        {
            // A class with public properties, like IntegrationEventDto, rather than the Domain record with its
            // constructor, so serializers treat it the same way as the other eventing contract types. It uses this
            // template's own namespace and folder, not the publisher's Domain package name.
            SetDefaultCollectionFormatter(CSharpCollectionFormatter.CreateList());
            AddTypeSource(TemplateId);
            // Fallback for a contract attribute typed with a Data Contract that isn't copied because this
            // application's own Domain designer has it (e.g. a shared Domain package), as on the message templates
            AddTypeSource(TemplateRoles.Domain.DataContract);
            AddTypeSource(IntegrationEventEnumTemplate.TemplateId);
            AddTypeSource(TemplateRoles.Domain.Enum);

            CSharpFile = new CSharpFile(this.GetNamespace(), this.GetFolderPath())
                .AddClass($"{Model.Name}")
                .OnBuild(file =>
                {
                    var @class = file.Classes.First();
                    var attributes = DataContractCopyModels.GetAttributes(Model);

                    var baseDataContract = DataContractCopyModels.GetBaseDataContract(Model);
                    if (baseDataContract != null)
                    {
                        @class.WithBaseType(GetTypeName(TemplateId, baseDataContract));
                    }

                    // Data Contracts can't be abstract (allowAbstract is false in the Domain designer)
                    @class.AddConstructor();

                    @class.AddMethod(@class.Name, "Create", method =>
                    {
                        method.Static();

                        foreach (var attribute in attributes)
                        {
                            method.AddParameter(GetTypeName(attribute.TypeReference), attribute.Name.ToLocalVariableName());
                        }

                        method.AddStatement(new CSharpObjectInitializerBlock($"return new {@class.Name}"), objectInitializer =>
                        {
                            foreach (var attribute in attributes)
                            {
                                objectInitializer.AddInitStatement(attribute.Name.ToPascalCase(), attribute.Name.ToLocalVariableName());
                            }

                            objectInitializer.WithSemicolon();
                        });
                    });

                    foreach (var attribute in attributes)
                    {
                        @class.AddProperty(GetTypeName(attribute.TypeReference), attribute.Name.ToPascalCase());
                    }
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