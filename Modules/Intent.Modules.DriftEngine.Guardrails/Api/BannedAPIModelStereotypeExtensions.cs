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
    public static class BannedAPIModelStereotypeExtensions
    {
        public static BannedAPI GetBannedAPI(this BannedAPIModel model)
        {
            var stereotype = model.GetStereotype(BannedAPI.DefinitionId);
            return stereotype != null ? new BannedAPI(stereotype) : null;
        }


        public static bool HasBannedAPI(this BannedAPIModel model)
        {
            return model.HasStereotype(BannedAPI.DefinitionId);
        }

        public static bool TryGetBannedAPI(this BannedAPIModel model, out BannedAPI stereotype)
        {
            if (!HasBannedAPI(model))
            {
                stereotype = null;
                return false;
            }

            stereotype = new BannedAPI(model.GetStereotype(BannedAPI.DefinitionId));
            return true;
        }

        public class BannedAPI
        {
            private IStereotype _stereotype;
            public const string DefinitionId = "826c504d-be57-4ce5-9df7-d2f8ef3641ae";

            public BannedAPI(IStereotype stereotype)
            {
                _stereotype = stereotype;
            }

            public string Name => _stereotype.Name;

            public string APIs()
            {
                return _stereotype.GetProperty<string>("APIs");
            }

            public string UseInstead()
            {
                return _stereotype.GetProperty<string>("Use Instead");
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