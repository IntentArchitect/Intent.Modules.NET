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
    public static class LayerModelStereotypeExtensions
    {
        public static Layer GetLayer(this LayerModel model)
        {
            var stereotype = model.GetStereotype(Layer.DefinitionId);
            return stereotype != null ? new Layer(stereotype) : null;
        }


        public static bool HasLayer(this LayerModel model)
        {
            return model.HasStereotype(Layer.DefinitionId);
        }

        public static bool TryGetLayer(this LayerModel model, out Layer stereotype)
        {
            if (!HasLayer(model))
            {
                stereotype = null;
                return false;
            }

            stereotype = new Layer(model.GetStereotype(Layer.DefinitionId));
            return true;
        }

        public class Layer
        {
            private IStereotype _stereotype;
            public const string DefinitionId = "13e74a03-0de5-44ad-967d-15912d39320a";

            public Layer(IStereotype stereotype)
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