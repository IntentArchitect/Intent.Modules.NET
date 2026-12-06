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
    public static class RequiredShapeModelStereotypeExtensions
    {
        public static RequiredShape GetRequiredShape(this RequiredShapeModel model)
        {
            var stereotype = model.GetStereotype(RequiredShape.DefinitionId);
            return stereotype != null ? new RequiredShape(stereotype) : null;
        }


        public static bool HasRequiredShape(this RequiredShapeModel model)
        {
            return model.HasStereotype(RequiredShape.DefinitionId);
        }

        public static bool TryGetRequiredShape(this RequiredShapeModel model, out RequiredShape stereotype)
        {
            if (!HasRequiredShape(model))
            {
                stereotype = null;
                return false;
            }

            stereotype = new RequiredShape(model.GetStereotype(RequiredShape.DefinitionId));
            return true;
        }

        public class RequiredShape
        {
            private IStereotype _stereotype;
            public const string DefinitionId = "9201f92a-65c8-424b-a26a-39c8f1c31eb3";

            public RequiredShape(IStereotype stereotype)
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

            public string MustDeriveFrom()
            {
                return _stereotype.GetProperty<string>("Must Derive From");
            }

            public string MustCarry()
            {
                return _stereotype.GetProperty<string>("Must Carry");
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