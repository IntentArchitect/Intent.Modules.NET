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
    public static class ProtectedFilesModelStereotypeExtensions
    {
        public static ProtectedFiles GetProtectedFiles(this ProtectedFilesModel model)
        {
            var stereotype = model.GetStereotype(ProtectedFiles.DefinitionId);
            return stereotype != null ? new ProtectedFiles(stereotype) : null;
        }


        public static bool HasProtectedFiles(this ProtectedFilesModel model)
        {
            return model.HasStereotype(ProtectedFiles.DefinitionId);
        }

        public static bool TryGetProtectedFiles(this ProtectedFilesModel model, out ProtectedFiles stereotype)
        {
            if (!HasProtectedFiles(model))
            {
                stereotype = null;
                return false;
            }

            stereotype = new ProtectedFiles(model.GetStereotype(ProtectedFiles.DefinitionId));
            return true;
        }

        public class ProtectedFiles
        {
            private IStereotype _stereotype;
            public const string DefinitionId = "f4dea776-8e5e-44a9-8f73-574353de608d";

            public ProtectedFiles(IStereotype stereotype)
            {
                _stereotype = stereotype;
            }

            public string Name => _stereotype.Name;

            public ProtectionOptions Protection()
            {
                return new ProtectionOptions(_stereotype.GetProperty<string>("Protection"));
            }

            public string Filter()
            {
                return _stereotype.GetProperty<string>("Filter");
            }

            public string Reason()
            {
                return _stereotype.GetProperty<string>("Reason");
            }

            public class ProtectionOptions
            {
                public readonly string Value;

                public ProtectionOptions(string value)
                {
                    Value = value;
                }

                public ProtectionOptionsEnum AsEnum()
                {
                    switch (Value)
                    {
                        case "Unchanged":
                            return ProtectionOptionsEnum.Unchanged;
                        case "Existing files frozen":
                            return ProtectionOptionsEnum.ExistingFilesFrozen;
                        case "No delete":
                            return ProtectionOptionsEnum.NoDelete;
                        default:
                            throw new ArgumentOutOfRangeException();
                    }
                }

                public bool IsUnchanged()
                {
                    return Value == "Unchanged";
                }
                public bool IsExistingFilesFrozen()
                {
                    return Value == "Existing files frozen";
                }
                public bool IsNoDelete()
                {
                    return Value == "No delete";
                }
            }

            public enum ProtectionOptionsEnum
            {
                Unchanged,
                ExistingFilesFrozen,
                NoDelete
            }
        }

    }
}