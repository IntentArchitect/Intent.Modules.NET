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
    public static class NoSwallowedExceptionsModelStereotypeExtensions
    {
        public static NoSwallowedExceptions GetNoSwallowedExceptions(this NoSwallowedExceptionsModel model)
        {
            var stereotype = model.GetStereotype(NoSwallowedExceptions.DefinitionId);
            return stereotype != null ? new NoSwallowedExceptions(stereotype) : null;
        }


        public static bool HasNoSwallowedExceptions(this NoSwallowedExceptionsModel model)
        {
            return model.HasStereotype(NoSwallowedExceptions.DefinitionId);
        }

        public static bool TryGetNoSwallowedExceptions(this NoSwallowedExceptionsModel model, out NoSwallowedExceptions stereotype)
        {
            if (!HasNoSwallowedExceptions(model))
            {
                stereotype = null;
                return false;
            }

            stereotype = new NoSwallowedExceptions(model.GetStereotype(NoSwallowedExceptions.DefinitionId));
            return true;
        }

        public class NoSwallowedExceptions
        {
            private IStereotype _stereotype;
            public const string DefinitionId = "d72ec301-ceb2-49d7-a60a-860338c31f73";

            public NoSwallowedExceptions(IStereotype stereotype)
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