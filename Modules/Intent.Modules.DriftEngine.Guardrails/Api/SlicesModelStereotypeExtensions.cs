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
    public static class SlicesModelStereotypeExtensions
    {
        public static Slices GetSlices(this SlicesModel model)
        {
            var stereotype = model.GetStereotype(Slices.DefinitionId);
            return stereotype != null ? new Slices(stereotype) : null;
        }


        public static bool HasSlices(this SlicesModel model)
        {
            return model.HasStereotype(Slices.DefinitionId);
        }

        public static bool TryGetSlices(this SlicesModel model, out Slices stereotype)
        {
            if (!HasSlices(model))
            {
                stereotype = null;
                return false;
            }

            stereotype = new Slices(model.GetStereotype(Slices.DefinitionId));
            return true;
        }

        public class Slices
        {
            private IStereotype _stereotype;
            public const string DefinitionId = "c8a10b2a-45b4-4ab1-9038-807197d05b09";

            public Slices(IStereotype stereotype)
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