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
    public static class NamingAndPlacementModelStereotypeExtensions
    {
        public static NamingAndPlacement GetNamingAndPlacement(this NamingAndPlacementModel model)
        {
            var stereotype = model.GetStereotype(NamingAndPlacement.DefinitionId);
            return stereotype != null ? new NamingAndPlacement(stereotype) : null;
        }


        public static bool HasNamingAndPlacement(this NamingAndPlacementModel model)
        {
            return model.HasStereotype(NamingAndPlacement.DefinitionId);
        }

        public static bool TryGetNamingAndPlacement(this NamingAndPlacementModel model, out NamingAndPlacement stereotype)
        {
            if (!HasNamingAndPlacement(model))
            {
                stereotype = null;
                return false;
            }

            stereotype = new NamingAndPlacement(model.GetStereotype(NamingAndPlacement.DefinitionId));
            return true;
        }

        public class NamingAndPlacement
        {
            private IStereotype _stereotype;
            public const string DefinitionId = "b15857b9-781f-4e79-80ea-aa2dadd2862d";

            public NamingAndPlacement(IStereotype stereotype)
            {
                _stereotype = stereotype;
            }

            public string Name => _stereotype.Name;

            public string TypesNamed()
            {
                return _stereotype.GetProperty<string>("Types Named");
            }

            public string TypesDerivingFrom()
            {
                return _stereotype.GetProperty<string>("Types Deriving From");
            }

            public string TypesCarrying()
            {
                return _stereotype.GetProperty<string>("Types Carrying");
            }

            public string MustBeNamed()
            {
                return _stereotype.GetProperty<string>("Must Be Named");
            }

            public string MustLiveUnder()
            {
                return _stereotype.GetProperty<string>("Must Live Under");
            }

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