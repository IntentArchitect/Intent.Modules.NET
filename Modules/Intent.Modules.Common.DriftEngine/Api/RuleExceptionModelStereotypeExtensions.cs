using System;
using System.Collections.Generic;
using System.Linq;
using Intent.Metadata.Models;
using Intent.Modules.Common;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.Templates.Api.ApiElementModelExtensions", Version = "1.0")]

namespace Intent.Common.DriftEngine.Api
{
    public static class RuleExceptionModelStereotypeExtensions
    {
        public static RuleException GetRuleException(this RuleExceptionModel model)
        {
            var stereotype = model.GetStereotype(RuleException.DefinitionId);
            return stereotype != null ? new RuleException(stereotype) : null;
        }


        public static bool HasRuleException(this RuleExceptionModel model)
        {
            return model.HasStereotype(RuleException.DefinitionId);
        }

        public static bool TryGetRuleException(this RuleExceptionModel model, out RuleException stereotype)
        {
            if (!HasRuleException(model))
            {
                stereotype = null;
                return false;
            }

            stereotype = new RuleException(model.GetStereotype(RuleException.DefinitionId));
            return true;
        }

        public class RuleException
        {
            private IStereotype _stereotype;
            public const string DefinitionId = "7d8c1ff1-9d74-4fd4-ad10-eb26f2d69c42";

            public RuleException(IStereotype stereotype)
            {
                _stereotype = stereotype;
            }

            public string Name => _stereotype.Name;

            public string Match()
            {
                return _stereotype.GetProperty<string>("Match");
            }

            public string Reason()
            {
                return _stereotype.GetProperty<string>("Reason");
            }

        }

    }
}