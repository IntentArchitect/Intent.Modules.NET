using System.Linq;
using Intent.Engine;
using Intent.IArchitect.Agent.Persistence.Model;
using Intent.Plugins;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Merge)]
[assembly: IntentTemplate("Intent.ModuleBuilder.Templates.Migrations.OnVersionMigration", Version = "1.0")]

namespace Intent.Modules.AspNetCore.IdentityService.Migrations
{
    /// <summary>
    /// Corrects two request DTOs the On-Install migration created in the consumer's Services model, so the manage
    /// endpoints can be used:
    /// <list type="bullet">
    /// <item><c>InfoRequestDto</c>'s <c>NewEmail</c>, <c>NewPassword</c> and <c>OldPassword</c> become nullable. They
    /// were non-nullable, so the generated validator required all three and a password-only change was refused.</item>
    /// <item><c>TwoFactorRequestDto</c>'s <c>ResetSharedKey</c>, <c>ResetRecoveryCodes</c> and <c>ForgetMachine</c>
    /// lose their Not Empty validation, which FluentValidation fails for <c>false</c>, so two-factor authentication
    /// could never be enabled.</item>
    /// </list>
    /// Only fields still in the shape the module created are changed, so a consumer's own edits are left alone.
    /// </summary>
    public class Migration_02_00_00_Pre_02 : IModuleMigration
    {
        private const string ServiceDesignerId = "81104ae6-2bc5-4bae-b05a-f987b0372d81";
        private const string DtoSpecializationTypeId = "fee0edca-4aa0-4f77-a524-6bbd84e78734";
        private const string DtoFieldSpecializationTypeId = "7baed1fd-469b-4980-8fd9-4cefb8331eb2";
        private const string StringTypeId = "d384db9c-a279-45e1-801e-e4e8099625f2";
        private const string ValidationsStereotypeId = "4b54a612-2664-4493-a1f7-dc0623aa03da";
        private const string NotEmptyPropertyId = "d144e1aa-b506-407a-b60b-716ce38b70bb";
        private static readonly string[] InfoRequestFields = ["NewEmail", "NewPassword", "OldPassword"];
        private static readonly string[] TwoFactorFlags = ["ResetSharedKey", "ResetRecoveryCodes", "ForgetMachine"];
        private readonly IApplicationConfigurationProvider _configurationProvider;

        public Migration_02_00_00_Pre_02(IApplicationConfigurationProvider configurationProvider)
        {
            _configurationProvider = configurationProvider;
        }

        [IntentFully]
        public string ModuleId => "Intent.AspNetCore.IdentityService";
        [IntentFully]
        public string ModuleVersion => "2.0.0-pre.2";

        public void Up()
        {
            var app = ApplicationPersistable.Load(_configurationProvider.GetApplicationConfig().FilePath);
            var designer = app.GetDesigner(ServiceDesignerId);
            if (designer is null)
            {
                return;
            }

            foreach (var package in designer.GetPackages())
            {
                var changed = false;

                foreach (var dto in package.GetElementsOfType(DtoSpecializationTypeId).Where(dto => dto.Name == "InfoRequestDto"))
                {
                    var fields = dto.ChildElements.Where(field =>
                        field.SpecializationTypeId == DtoFieldSpecializationTypeId &&
                        InfoRequestFields.Contains(field.Name) &&
                        field.TypeReference?.TypeId == StringTypeId &&
                        !field.TypeReference.IsNullable);

                    foreach (var field in fields)
                    {
                        field.TypeReference.IsNullable = true;
                        field.Display = $"{field.Name}: string?";
                        changed = true;
                    }
                }

                foreach (var dto in package.GetElementsOfType(DtoSpecializationTypeId).Where(dto => dto.Name == "TwoFactorRequestDto"))
                {
                    var notEmptyProperties = dto.ChildElements
                        .Where(field => field.SpecializationTypeId == DtoFieldSpecializationTypeId && TwoFactorFlags.Contains(field.Name))
                        .SelectMany(field => field.Stereotypes ?? [])
                        .Where(stereotype => stereotype.DefinitionId == ValidationsStereotypeId)
                        .SelectMany(stereotype => stereotype.Properties ?? [])
                        .Where(property => property.DefinitionId == NotEmptyPropertyId && property.Value == "true");

                    foreach (var property in notEmptyProperties)
                    {
                        property.Value = "false";
                        changed = true;
                    }
                }

                if (changed)
                {
                    package.Save();
                }
            }
        }

        public void Down()
        {
        }
    }
}
