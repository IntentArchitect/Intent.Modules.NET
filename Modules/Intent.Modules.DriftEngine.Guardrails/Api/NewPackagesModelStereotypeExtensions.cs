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
    public static class NewPackagesModelStereotypeExtensions
    {
        public static NewPackages GetNewPackages(this NewPackagesModel model)
        {
            var stereotype = model.GetStereotype(NewPackages.DefinitionId);
            return stereotype != null ? new NewPackages(stereotype) : null;
        }


        public static bool HasNewPackages(this NewPackagesModel model)
        {
            return model.HasStereotype(NewPackages.DefinitionId);
        }

        public static bool TryGetNewPackages(this NewPackagesModel model, out NewPackages stereotype)
        {
            if (!HasNewPackages(model))
            {
                stereotype = null;
                return false;
            }

            stereotype = new NewPackages(model.GetStereotype(NewPackages.DefinitionId));
            return true;
        }

        public class NewPackages
        {
            private IStereotype _stereotype;
            public const string DefinitionId = "06193310-291d-49b7-90d7-f2dcd2205cff";

            public NewPackages(IStereotype stereotype)
            {
                _stereotype = stereotype;
            }

            public string Name => _stereotype.Name;

            public ModeOptions Mode()
            {
                return new ModeOptions(_stereotype.GetProperty<string>("Mode"));
            }

            public string Allowed()
            {
                return _stereotype.GetProperty<string>("Allowed");
            }

            public bool MajorUpgrades()
            {
                return _stereotype.GetProperty<bool>("Major Upgrades");
            }

            public string Filter()
            {
                return _stereotype.GetProperty<string>("Filter");
            }

            public string Reason()
            {
                return _stereotype.GetProperty<string>("Reason");
            }

            public class ModeOptions
            {
                public readonly string Value;

                public ModeOptions(string value)
                {
                    Value = value;
                }

                public ModeOptionsEnum AsEnum()
                {
                    switch (Value)
                    {
                        case "Needs approval":
                            return ModeOptionsEnum.NeedsApproval;
                        case "Allowlist":
                            return ModeOptionsEnum.Allowlist;
                        default:
                            throw new ArgumentOutOfRangeException();
                    }
                }

                public bool IsNeedsApproval()
                {
                    return Value == "Needs approval";
                }
                public bool IsAllowlist()
                {
                    return Value == "Allowlist";
                }
            }

            public enum ModeOptionsEnum
            {
                NeedsApproval,
                Allowlist
            }
        }

    }
}