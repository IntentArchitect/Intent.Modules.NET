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
    public static class MustBeModelledModelStereotypeExtensions
    {
        public static MustBeModelled GetMustBeModelled(this MustBeModelledModel model)
        {
            var stereotype = model.GetStereotype(MustBeModelled.DefinitionId);
            return stereotype != null ? new MustBeModelled(stereotype) : null;
        }


        public static bool HasMustBeModelled(this MustBeModelledModel model)
        {
            return model.HasStereotype(MustBeModelled.DefinitionId);
        }

        public static bool TryGetMustBeModelled(this MustBeModelledModel model, out MustBeModelled stereotype)
        {
            if (!HasMustBeModelled(model))
            {
                stereotype = null;
                return false;
            }

            stereotype = new MustBeModelled(model.GetStereotype(MustBeModelled.DefinitionId));
            return true;
        }

        public class MustBeModelled
        {
            private IStereotype _stereotype;
            public const string DefinitionId = "e8be7bdb-c99f-444e-ae06-7952353911be";

            public MustBeModelled(IStereotype stereotype)
            {
                _stereotype = stereotype;
            }

            public string Name => _stereotype.Name;

            public WhatOptions[] What()
            {
                return _stereotype.GetProperty<string[]>("What")?.Select(x => new WhatOptions(x)).ToArray() ?? new WhatOptions[0];
            }

            public string Filter()
            {
                return _stereotype.GetProperty<string>("Filter");
            }

            public string Reason()
            {
                return _stereotype.GetProperty<string>("Reason");
            }

            public class WhatOptions
            {
                public readonly string Value;

                public WhatOptions(string value)
                {
                    Value = value;
                }

                public WhatOptionsEnum AsEnum()
                {
                    switch (Value)
                    {
                        case "Files":
                            return WhatOptionsEnum.Files;
                        case "Types":
                            return WhatOptionsEnum.Types;
                        case "Members":
                            return WhatOptionsEnum.Members;
                        case "Interactions":
                            return WhatOptionsEnum.Interactions;
                        case "Exposed types":
                            return WhatOptionsEnum.ExposedTypes;
                        case "Values":
                            return WhatOptionsEnum.Values;
                        case "Indexes":
                            return WhatOptionsEnum.Indexes;
                        case "Endpoints":
                            return WhatOptionsEnum.Endpoints;
                        case "Regions":
                            return WhatOptionsEnum.Regions;
                        default:
                            throw new ArgumentOutOfRangeException();
                    }
                }

                public bool IsFiles()
                {
                    return Value == "Files";
                }
                public bool IsTypes()
                {
                    return Value == "Types";
                }
                public bool IsMembers()
                {
                    return Value == "Members";
                }
                public bool IsInteractions()
                {
                    return Value == "Interactions";
                }
                public bool IsExposedTypes()
                {
                    return Value == "Exposed types";
                }
                public bool IsValues()
                {
                    return Value == "Values";
                }
                public bool IsIndexes()
                {
                    return Value == "Indexes";
                }
                public bool IsEndpoints()
                {
                    return Value == "Endpoints";
                }
                public bool IsRegions()
                {
                    return Value == "Regions";
                }
            }

            public enum WhatOptionsEnum
            {
                Files,
                Types,
                Members,
                Interactions,
                ExposedTypes,
                Values,
                Indexes,
                Endpoints,
                Regions
            }
        }

    }
}