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
    public static class SuppressionsNeedAReasonModelStereotypeExtensions
    {
        public static SuppressionsNeedAReason GetSuppressionsNeedAReason(this SuppressionsNeedAReasonModel model)
        {
            var stereotype = model.GetStereotype(SuppressionsNeedAReason.DefinitionId);
            return stereotype != null ? new SuppressionsNeedAReason(stereotype) : null;
        }


        public static bool HasSuppressionsNeedAReason(this SuppressionsNeedAReasonModel model)
        {
            return model.HasStereotype(SuppressionsNeedAReason.DefinitionId);
        }

        public static bool TryGetSuppressionsNeedAReason(this SuppressionsNeedAReasonModel model, out SuppressionsNeedAReason stereotype)
        {
            if (!HasSuppressionsNeedAReason(model))
            {
                stereotype = null;
                return false;
            }

            stereotype = new SuppressionsNeedAReason(model.GetStereotype(SuppressionsNeedAReason.DefinitionId));
            return true;
        }

        public class SuppressionsNeedAReason
        {
            private IStereotype _stereotype;
            public const string DefinitionId = "c79edf82-5b57-4725-aab5-c63bdf9f5ccb";

            public SuppressionsNeedAReason(IStereotype stereotype)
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