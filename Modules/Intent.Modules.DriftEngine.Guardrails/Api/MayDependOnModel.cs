using System;
using System.Collections.Generic;
using System.Linq;
using Intent.Metadata.Models;
using Intent.Modules.Common;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.Templates.Api.ApiAssociationModel", Version = "1.0")]

namespace Intent.DriftEngine.Guardrails.Api
{
    [IntentManaged(Mode.Fully, Signature = Mode.Fully)]
    public class MayDependOnModel : IMetadataModel
    {
        public const string SpecializationType = "May Depend On";
        public const string SpecializationTypeId = "6e6c4b1a-3a48-462e-9da0-fba7f182c5c0";
        protected readonly IAssociation _association;
        protected DependentLayerModel _sourceEnd;
        protected AllowedLayerModel _targetEnd;

        public MayDependOnModel(IAssociation association, string requiredType = SpecializationType)
        {
            if (!requiredType.Equals(association.SpecializationType, StringComparison.InvariantCultureIgnoreCase))
            {
                throw new Exception($"Cannot create a '{GetType().Name}' from association with specialization type '{association.SpecializationType}'. Must be of type '{SpecializationType}'");
            }
            _association = association;
        }

        public static MayDependOnModel CreateFromEnd(IAssociationEnd associationEnd)
        {
            var association = new MayDependOnModel(associationEnd.Association);
            return association;
        }

        public string Id => _association.Id;

        public DependentLayerModel SourceEnd => _sourceEnd ??= new DependentLayerModel(_association.SourceEnd, this);

        public AllowedLayerModel TargetEnd => _targetEnd ??= new AllowedLayerModel(_association.TargetEnd, this);

        public IAssociation InternalAssociation => _association;

        public override string ToString()
        {
            return _association.ToString();
        }

        public bool Equals(MayDependOnModel other)
        {
            return Equals(_association, other?._association);
        }

        public override bool Equals(object obj)
        {
            if (ReferenceEquals(null, obj)) return false;
            if (ReferenceEquals(this, obj)) return true;
            if (obj.GetType() != this.GetType()) return false;
            return Equals((MayDependOnModel)obj);
        }

        public override int GetHashCode()
        {
            return (_association != null ? _association.GetHashCode() : 0);
        }
    }

    [IntentManaged(Mode.Fully)]
    public class DependentLayerModel : MayDependOnEndModel
    {
        public const string SpecializationTypeId = "6728a5ba-8493-448b-89d5-51f7ce4bdff2";
        public const string SpecializationType = "Dependent Layer";

        public DependentLayerModel(IAssociationEnd associationEnd, MayDependOnModel association) : base(associationEnd, association)
        {
        }
    }

    [IntentManaged(Mode.Fully)]
    public class AllowedLayerModel : MayDependOnEndModel
    {
        public const string SpecializationTypeId = "2b6e4f4a-f54b-4957-b930-5ee8f7d810f5";
        public const string SpecializationType = "Allowed Layer";

        public AllowedLayerModel(IAssociationEnd associationEnd, MayDependOnModel association) : base(associationEnd, association)
        {
        }
    }

    [IntentManaged(Mode.Fully)]
    public class MayDependOnEndModel : ITypeReference, IMetadataModel, IHasName, IHasStereotypes, IElementWrapper
    {
        protected readonly IAssociationEnd _associationEnd;
        private readonly MayDependOnModel _association;

        public MayDependOnEndModel(IAssociationEnd associationEnd, MayDependOnModel association)
        {
            _associationEnd = associationEnd;
            _association = association;
        }

        public static MayDependOnEndModel Create(IAssociationEnd associationEnd)
        {
            var association = new MayDependOnModel(associationEnd.Association);
            return association.TargetEnd.Id == associationEnd.Id ? (MayDependOnEndModel)association.TargetEnd : association.SourceEnd;
        }

        public string Id => _associationEnd.Id;
        public string SpecializationType => _associationEnd.SpecializationType;
        public string SpecializationTypeId => _associationEnd.SpecializationTypeId;
        public string Name => _associationEnd.Name;
        public MayDependOnModel Association => _association;
        public IElement InternalElement => _associationEnd;
        public IAssociationEnd InternalAssociationEnd => _associationEnd;
        public IAssociation InternalAssociation => _association.InternalAssociation;
        public bool IsNavigable => _associationEnd.IsNavigable;
        public bool IsNullable => _associationEnd.TypeReference.IsNullable;
        public bool IsCollection => _associationEnd.TypeReference.IsCollection;
        public ICanBeReferencedType Element => _associationEnd.TypeReference.Element;
        public IEnumerable<ITypeReference> GenericTypeParameters => _associationEnd.TypeReference.GenericTypeParameters;
        public ITypeReference TypeReference => this;
        public IPackage Package => Element?.Package;
        public string Comment => _associationEnd.Comment;
        public IEnumerable<IStereotype> Stereotypes => _associationEnd.Stereotypes;

        public MayDependOnEndModel OtherEnd()
        {
            return this.Equals(_association.SourceEnd) ? (MayDependOnEndModel)_association.TargetEnd : (MayDependOnEndModel)_association.SourceEnd;
        }

        public bool IsTargetEnd()
        {
            return _associationEnd.IsTargetEnd();
        }

        public bool IsSourceEnd()
        {
            return _associationEnd.IsSourceEnd();
        }

        public override string ToString()
        {
            return _associationEnd.ToString();
        }

        public bool Equals(MayDependOnEndModel other)
        {
            return Equals(_associationEnd, other._associationEnd);
        }

        public override bool Equals(object obj)
        {
            if (ReferenceEquals(null, obj)) return false;
            if (ReferenceEquals(this, obj)) return true;
            if (obj.GetType() != this.GetType()) return false;
            return Equals((MayDependOnEndModel)obj);
        }

        public override int GetHashCode()
        {
            return (_associationEnd != null ? _associationEnd.GetHashCode() : 0);
        }
    }

    [IntentManaged(Mode.Fully)]
    public static class MayDependOnEndModelExtensions
    {
        public static bool IsMayDependOnEndModel(this ICanBeReferencedType type)
        {
            return IsAllowedLayerModel(type) || IsDependentLayerModel(type);
        }

        public static MayDependOnEndModel AsMayDependOnEndModel(this ICanBeReferencedType type)
        {
            return (MayDependOnEndModel)type.AsAllowedLayerModel() ?? (MayDependOnEndModel)type.AsDependentLayerModel();
        }

        public static bool IsAllowedLayerModel(this ICanBeReferencedType type)
        {
            return type != null && type is IAssociationEnd associationEnd && associationEnd.SpecializationTypeId == AllowedLayerModel.SpecializationTypeId;
        }

        public static AllowedLayerModel AsAllowedLayerModel(this ICanBeReferencedType type)
        {
            return type.IsAllowedLayerModel() ? new MayDependOnModel(((IAssociationEnd)type).Association).TargetEnd : null;
        }

        public static bool IsDependentLayerModel(this ICanBeReferencedType type)
        {
            return type != null && type is IAssociationEnd associationEnd && associationEnd.SpecializationTypeId == DependentLayerModel.SpecializationTypeId;
        }

        public static DependentLayerModel AsDependentLayerModel(this ICanBeReferencedType type)
        {
            return type.IsDependentLayerModel() ? new MayDependOnModel(((IAssociationEnd)type).Association).SourceEnd : null;
        }
    }
}