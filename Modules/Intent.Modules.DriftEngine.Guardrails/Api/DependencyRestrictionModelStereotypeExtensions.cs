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
    public static class DependencyRestrictionModelStereotypeExtensions
    {
        public static DependencyRestriction GetDependencyRestriction(this DependencyRestrictionModel model)
        {
            var stereotype = model.GetStereotype(DependencyRestriction.DefinitionId);
            return stereotype != null ? new DependencyRestriction(stereotype) : null;
        }


        public static bool HasDependencyRestriction(this DependencyRestrictionModel model)
        {
            return model.HasStereotype(DependencyRestriction.DefinitionId);
        }

        public static bool TryGetDependencyRestriction(this DependencyRestrictionModel model, out DependencyRestriction stereotype)
        {
            if (!HasDependencyRestriction(model))
            {
                stereotype = null;
                return false;
            }

            stereotype = new DependencyRestriction(model.GetStereotype(DependencyRestriction.DefinitionId));
            return true;
        }

        public class DependencyRestriction
        {
            private IStereotype _stereotype;
            public const string DefinitionId = "de773a56-f62c-4a4a-853d-d011fbf8be82";

            public DependencyRestriction(IStereotype stereotype)
            {
                _stereotype = stereotype;
            }

            public string Name => _stereotype.Name;

            public string Namespaces()
            {
                return _stereotype.GetProperty<string>("Namespaces");
            }

            public string Packages()
            {
                return _stereotype.GetProperty<string>("Packages");
            }

            public string Projects()
            {
                return _stereotype.GetProperty<string>("Projects");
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