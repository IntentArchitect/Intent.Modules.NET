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
    public static class ReadOnlyQueriesModelStereotypeExtensions
    {
        public static ReadOnlyQueries GetReadOnlyQueries(this ReadOnlyQueriesModel model)
        {
            var stereotype = model.GetStereotype(ReadOnlyQueries.DefinitionId);
            return stereotype != null ? new ReadOnlyQueries(stereotype) : null;
        }


        public static bool HasReadOnlyQueries(this ReadOnlyQueriesModel model)
        {
            return model.HasStereotype(ReadOnlyQueries.DefinitionId);
        }

        public static bool TryGetReadOnlyQueries(this ReadOnlyQueriesModel model, out ReadOnlyQueries stereotype)
        {
            if (!HasReadOnlyQueries(model))
            {
                stereotype = null;
                return false;
            }

            stereotype = new ReadOnlyQueries(model.GetStereotype(ReadOnlyQueries.DefinitionId));
            return true;
        }

        public class ReadOnlyQueries
        {
            private IStereotype _stereotype;
            public const string DefinitionId = "a58b7dab-7184-4be2-be22-539c4e4049b6";

            public ReadOnlyQueries(IStereotype stereotype)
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