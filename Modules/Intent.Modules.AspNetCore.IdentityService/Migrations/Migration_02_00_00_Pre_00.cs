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
    /// 2.0.0 returns AccessTokenResponseDto.ExpiresIn as the token lifetime in seconds (long), per OAuth 2.0 and
    /// ASP.NET Core Identity, instead of an absolute DateTime. The DTO lives in the consumer's own Services model
    /// (created once by the On-Install migration), so existing consumers' field type is converted here.
    /// </summary>
    public class Migration_02_00_00_Pre_00 : IModuleMigration
    {
        private const string ServiceDesignerId = "81104ae6-2bc5-4bae-b05a-f987b0372d81";
        private const string DtoSpecializationTypeId = "fee0edca-4aa0-4f77-a524-6bbd84e78734";
        private const string DtoFieldSpecializationTypeId = "7baed1fd-469b-4980-8fd9-4cefb8331eb2";
        private const string DateTimeTypeId = "a4107c29-7851-4121-9416-cf1236908f1e";
        private const string LongTypeId = "33013006-E404-48C2-AC46-24EF5A5774FD";
        private readonly IApplicationConfigurationProvider _configurationProvider;

        public Migration_02_00_00_Pre_00(IApplicationConfigurationProvider configurationProvider)
        {
            _configurationProvider = configurationProvider;
        }

        [IntentFully]
        public string ModuleId => "Intent.AspNetCore.IdentityService";
        [IntentFully]
        public string ModuleVersion => "2.0.0-pre.0";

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
                var dtos = package.GetElementsOfType(DtoSpecializationTypeId)
                    .Where(dto => dto.Name == "AccessTokenResponseDto");

                foreach (var dto in dtos)
                {
                    var expiresIn = dto.ChildElements.FirstOrDefault(field =>
                        field.SpecializationTypeId == DtoFieldSpecializationTypeId &&
                        field.Name == "ExpiresIn" &&
                        field.TypeReference?.TypeId == DateTimeTypeId);

                    if (expiresIn is null)
                    {
                        continue;
                    }

                    expiresIn.TypeReference.TypeId = LongTypeId;
                    expiresIn.Display = "ExpiresIn: long";
                    changed = true;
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
