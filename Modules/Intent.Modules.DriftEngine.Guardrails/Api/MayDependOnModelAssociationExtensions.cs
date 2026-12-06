using System.Collections.Generic;
using System.Linq;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.Templates.Api.ApiAssociationModelExtensions", Version = "1.0")]

namespace Intent.DriftEngine.Guardrails.Api
{
    public static class MayDependOnModelAssociationExtensions
    {
        [IntentManaged(Mode.Fully)]
        public static IList<AllowedLayerModel> MayDependOn(this LayerModel model)
        {
            return model.InternalElement.AssociatedElements
                .Where(x => x.Association.SpecializationType == MayDependOnModel.SpecializationType && x.IsTargetEnd())
                .Select(x => MayDependOnModel.CreateFromEnd(x).TargetEnd)
                .ToList();
        }

        [IntentManaged(Mode.Fully)]
        public static IList<DependentLayerModel> DependentLayers(this LayerModel model)
        {
            return model.InternalElement.AssociatedElements
                .Where(x => x.Association.SpecializationType == MayDependOnModel.SpecializationType && x.IsSourceEnd())
                .Select(x => MayDependOnModel.CreateFromEnd(x).SourceEnd)
                .ToList();
        }

        [IntentManaged(Mode.Fully)]
        public static IList<MayDependOnEndModel> MayDependOnEnds(this LayerModel model)
        {
            return model.InternalElement.AssociatedElements
                .Where(x => x.IsMayDependOnEndModel())
                .Select(MayDependOnEndModel.Create)
                .ToList();
        }

    }
}