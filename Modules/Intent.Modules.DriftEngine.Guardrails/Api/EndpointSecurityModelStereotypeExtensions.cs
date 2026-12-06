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
    public static class EndpointSecurityModelStereotypeExtensions
    {
        public static EndpointSecurity GetEndpointSecurity(this EndpointSecurityModel model)
        {
            var stereotype = model.GetStereotype(EndpointSecurity.DefinitionId);
            return stereotype != null ? new EndpointSecurity(stereotype) : null;
        }


        public static bool HasEndpointSecurity(this EndpointSecurityModel model)
        {
            return model.HasStereotype(EndpointSecurity.DefinitionId);
        }

        public static bool TryGetEndpointSecurity(this EndpointSecurityModel model, out EndpointSecurity stereotype)
        {
            if (!HasEndpointSecurity(model))
            {
                stereotype = null;
                return false;
            }

            stereotype = new EndpointSecurity(model.GetStereotype(EndpointSecurity.DefinitionId));
            return true;
        }

        public class EndpointSecurity
        {
            private IStereotype _stereotype;
            public const string DefinitionId = "c1fcd56c-e2db-4db2-b89f-8c0f70e51dcb";

            public EndpointSecurity(IStereotype stereotype)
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