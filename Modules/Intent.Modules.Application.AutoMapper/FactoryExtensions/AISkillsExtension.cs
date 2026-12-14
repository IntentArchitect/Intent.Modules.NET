using System;
using Intent.Engine;
using Intent.Modules.Application.AutoMapper.Settings;
using Intent.Modules.Common;
using Intent.Modules.Common.FileBuilders.MarkdownFileBuilder;
using Intent.Modules.Common.Plugins;
using Intent.Modules.Constants;
using Intent.Plugins.FactoryExtensions;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.Templates.FactoryExtension", Version = "1.0")]

namespace Intent.Modules.Application.AutoMapper.FactoryExtensions
{
    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public class AISkillsExtension : FactoryExtensionBase
    {
        public override string Id => "Intent.Application.AutoMapper.AISkillsExtension";

        [IntentManaged(Mode.Ignore)]
        public override int Order => 2; // After the EF Core and EF repository guidance (Orders 0 and 1), so "Mapping" follows "Persistence"

        protected override void OnAfterTemplateRegistrations(IApplication application)
        {
            // Where a generated DTO's mapping lives depends on the Profile Location setting, so the rule and the
            // example are written for the setting the application uses. Only "profile-separate" changes the wording:
            // an unset setting falls back to "profile-in-dto", the documented default.
            var profileInDto = !application.Settings.GetAutoMapperSettings().ProfileLocation().IsProfileSeparate();

            foreach (var skill in application.FindTemplateInstances<IMarkdownFileBuilderTemplate>(TemplateRoles.AI.Context.SkillsHandler))
            {
                // A domain event handler returns no DTO, so the DTO mapping guidance does not apply to it.
                if (skill.Id.Contains("DomainEventHandler", StringComparison.Ordinal))
                {
                    continue;
                }

                skill.MarkdownFile.OnBuild(file => AddAutoMapperGuidanceSection(file, profileInDto));
            }
        }

        private static void AddAutoMapperGuidanceSection(IMarkdownFile file, bool profileInDto)
        {
            var generatedMappingLocation = profileInDto
                ? "a generated DTO declares it in its own `Mapping(Profile)` (`IMapFrom<TEntity>`), anything else in a `Profile` class"
                : "a generated DTO has it in its `<Dto>Profile` class under `Mappings/<Aggregate>/`, anything else in another `Profile` class";

            file.WithSection("Mapping (AutoMapper)", section =>
            {
                section.WithListItem($"Return entity-shaped `*Dto` types through AutoMapper, not `new XxxDto {{ … }}`: use the generated `MapToXxxDto(_mapper)` and `MapToXxxDtoList(_mapper)` extensions where they exist, otherwise `Map` or `ProjectTo`. Before you use a mapping, find its `CreateMap<TEntity, TDto>()`: {generatedMappingLocation}. A `ProjectTo` call that compiles, or a mapping for another type, does not prove it exists. If there is none, add a profile, nested mappings included, as `Mappings/<Aggregate>/<Entity>DtoProfile.cs` in the Application project, and never map a DTO a second time. Profiles are found by assembly scanning, so leave the AutoMapper registration alone.");
                section.WithListItem("Build a DTO by hand only when it is not entity-shaped, an aggregation for example, and say why in a comment. A missing mapping is not a reason: add it.");
                section.WithCodeBlock(profileInDto
                    ? """
                    // Generated DTO: the mapping is on the DTO, and MapToCustomerDto is generated with it
                    public class CustomerDto : IMapFrom<Customer>
                    {
                        public void Mapping(Profile profile) => profile.CreateMap<Customer, CustomerDto>();
                    }

                    return customer.MapToCustomerDto(_mapper);

                    // No mapping yet: Mappings/Customers/CustomerSummaryDtoProfile.cs
                    public class CustomerSummaryDtoProfile : Profile
                    {
                        public CustomerSummaryDtoProfile() => CreateMap<Customer, CustomerSummaryDto>();
                    }
                    """
                    : """
                    // Generated DTO: Mappings/Customers/CustomerDtoProfile.cs holds the profile and MapToCustomerDto
                    return customer.MapToCustomerDto(_mapper);

                    // No mapping yet: Mappings/Customers/CustomerSummaryDtoProfile.cs
                    public class CustomerSummaryDtoProfile : Profile
                    {
                        public CustomerSummaryDtoProfile() => CreateMap<Customer, CustomerSummaryDto>();
                    }
                    """, "csharp", "Example");
            });
        }
    }
}
