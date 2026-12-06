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
    public static class NoPlaceholdersModelStereotypeExtensions
    {
        public static NoPlaceholders GetNoPlaceholders(this NoPlaceholdersModel model)
        {
            var stereotype = model.GetStereotype(NoPlaceholders.DefinitionId);
            return stereotype != null ? new NoPlaceholders(stereotype) : null;
        }


        public static bool HasNoPlaceholders(this NoPlaceholdersModel model)
        {
            return model.HasStereotype(NoPlaceholders.DefinitionId);
        }

        public static bool TryGetNoPlaceholders(this NoPlaceholdersModel model, out NoPlaceholders stereotype)
        {
            if (!HasNoPlaceholders(model))
            {
                stereotype = null;
                return false;
            }

            stereotype = new NoPlaceholders(model.GetStereotype(NoPlaceholders.DefinitionId));
            return true;
        }

        public class NoPlaceholders
        {
            private IStereotype _stereotype;
            public const string DefinitionId = "a83d8ebb-1c73-4a13-9d8a-ab730aa4d30d";

            public NoPlaceholders(IStereotype stereotype)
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