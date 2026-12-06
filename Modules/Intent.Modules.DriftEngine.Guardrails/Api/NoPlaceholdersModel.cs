using System;
using System.Collections.Generic;
using System.Linq;
using Intent.Metadata.Models;
using Intent.Modules.Common;
using Intent.Modules.Common.Types.Api;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.Templates.Api.ApiElementModel", Version = "1.0")]

namespace Intent.DriftEngine.Guardrails.Api
{
    [IntentManaged(Mode.Fully, Signature = Mode.Fully)]
    public class NoPlaceholdersModel : IMetadataModel, IHasStereotypes, IHasName, IElementWrapper, IHasFolder
    {
        public const string SpecializationType = "No Placeholders";
        public const string SpecializationTypeId = "29184e2b-be29-4659-b167-f470403da952";
        protected readonly IElement _element;

        [IntentManaged(Mode.Fully)]
        public NoPlaceholdersModel(IElement element, string requiredType = SpecializationTypeId)
        {
            if (!requiredType.Equals(element.SpecializationType, StringComparison.InvariantCultureIgnoreCase) && !requiredType.Equals(element.SpecializationTypeId, StringComparison.InvariantCultureIgnoreCase))
            {
                throw new Exception($"Cannot create a '{GetType().Name}' from element with specialization type '{element.SpecializationType}'. Must be of type '{SpecializationType}'");
            }
            _element = element;
            Folder = _element.ParentElement?.SpecializationTypeId == FolderModel.SpecializationTypeId ? new FolderModel(_element.ParentElement) : null;
        }

        public string Id => _element.Id;

        public string Name => _element.Name;

        public string Comment => _element.Comment;

        public IEnumerable<IStereotype> Stereotypes => _element.Stereotypes;

        public FolderModel Folder { get; }

        public IElement InternalElement => _element;

        public IList<RuleExceptionModel> Exceptions => _element.ChildElements
            .GetElementsOfType(RuleExceptionModel.SpecializationTypeId)
            .Select(x => new RuleExceptionModel(x))
            .ToList();

        public override string ToString()
        {
            return _element.ToString();
        }

        public bool Equals(NoPlaceholdersModel other)
        {
            return Equals(_element, other?._element);
        }

        public override bool Equals(object obj)
        {
            if (ReferenceEquals(null, obj)) return false;
            if (ReferenceEquals(this, obj)) return true;
            if (obj.GetType() != this.GetType()) return false;
            return Equals((NoPlaceholdersModel)obj);
        }

        public override int GetHashCode()
        {
            return (_element != null ? _element.GetHashCode() : 0);
        }
    }

    [IntentManaged(Mode.Fully)]
    public static class NoPlaceholdersModelExtensions
    {

        public static bool IsNoPlaceholdersModel(this ICanBeReferencedType type)
        {
            return type != null && type is IElement element && element.SpecializationTypeId == NoPlaceholdersModel.SpecializationTypeId;
        }

        public static NoPlaceholdersModel AsNoPlaceholdersModel(this ICanBeReferencedType type)
        {
            return type.IsNoPlaceholdersModel() ? new NoPlaceholdersModel((IElement)type) : null;
        }
    }
}