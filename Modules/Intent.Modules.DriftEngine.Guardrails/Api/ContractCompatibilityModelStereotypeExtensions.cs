using System;
using System.Collections.Generic;
using System.Linq;
using Intent.Metadata.Models;
using Intent.Modules.Common;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.Templates.Api.ApiElementModelExtensions", Version = "1.0")]

namespace Intent.DriftEngine.Guardrails.Api
{
    public static class ContractCompatibilityModelStereotypeExtensions
    {
        public static ContractCompatibility GetContractCompatibility(this ContractCompatibilityModel model)
        {
            var stereotype = model.GetStereotype(ContractCompatibility.DefinitionId);
            return stereotype != null ? new ContractCompatibility(stereotype) : null;
        }


        public static bool HasContractCompatibility(this ContractCompatibilityModel model)
        {
            return model.HasStereotype(ContractCompatibility.DefinitionId);
        }

        public static bool TryGetContractCompatibility(this ContractCompatibilityModel model, out ContractCompatibility stereotype)
        {
            if (!HasContractCompatibility(model))
            {
                stereotype = null;
                return false;
            }

            stereotype = new ContractCompatibility(model.GetStereotype(ContractCompatibility.DefinitionId));
            return true;
        }

        public class ContractCompatibility
        {
            private IStereotype _stereotype;
            public const string DefinitionId = "8b6a5e7d-fc72-445e-ad86-3b1ab62a2949";

            public ContractCompatibility(IStereotype stereotype)
            {
                _stereotype = stereotype;
            }

            public string Name => _stereotype.Name;

            public string Filter()
            {
                return _stereotype.GetProperty<string>("Filter");
            }

            public string Reason()
            {
                return _stereotype.GetProperty<string>("Reason");
            }

        }

    }
}