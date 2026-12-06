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
    public static class AggregateBoundariesModelStereotypeExtensions
    {
        public static AggregateBoundaries GetAggregateBoundaries(this AggregateBoundariesModel model)
        {
            var stereotype = model.GetStereotype(AggregateBoundaries.DefinitionId);
            return stereotype != null ? new AggregateBoundaries(stereotype) : null;
        }


        public static bool HasAggregateBoundaries(this AggregateBoundariesModel model)
        {
            return model.HasStereotype(AggregateBoundaries.DefinitionId);
        }

        public static bool TryGetAggregateBoundaries(this AggregateBoundariesModel model, out AggregateBoundaries stereotype)
        {
            if (!HasAggregateBoundaries(model))
            {
                stereotype = null;
                return false;
            }

            stereotype = new AggregateBoundaries(model.GetStereotype(AggregateBoundaries.DefinitionId));
            return true;
        }

        public class AggregateBoundaries
        {
            private IStereotype _stereotype;
            public const string DefinitionId = "4d338aa2-8e0b-4073-b53e-f6d9048bd91a";

            public AggregateBoundaries(IStereotype stereotype)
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