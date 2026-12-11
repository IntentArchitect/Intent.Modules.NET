using System;
using System.Collections.Generic;
using System.Linq;
using Intent.Metadata.Models;

namespace Intent.Modules.Types.Net
{
    /// <summary>
    /// Reads the Interface element and Implements association of <c>Intent.Modelers.Types</c> straight off the
    /// metadata, by type id. This module never loads another modeler's typed API, so it works in an application
    /// that has any subset of the Domain, Services, Eventing and User Interface designers.
    /// </summary>
    public static class InterfaceMetadata
    {
        /// <summary><c>Intent.Modelers.Types</c> "Interface" element type.</summary>
        public const string InterfaceTypeId = "41df2fbc-9dc3-46c4-a514-f9f3235385f4";

        /// <summary><c>Intent.Modelers.Types</c> "Implements Target End", the end that points at the interface.</summary>
        public const string ImplementsTargetEndTypeId = "f005f06e-2374-4a0f-9ebb-3cfdb22d7f6d";

        public const string DomainDesignerName = "Domain";
        public const string ServicesDesignerName = "Services";
        public const string EventingDesignerId = "822e4254-9ced-4dd1-ad56-500b861f7e4d";
        public const string UserInterfaceDesignerId = "f492faed-0665-4513-9853-5a230721786f";

        /// <summary><c>Intent.Common.CSharp</c> "C#" stereotype: Type, Namespace, Is Primitive, Is Collection.</summary>
        public const string CSharpStereotypeId = "30c5995e-17ab-4cc7-8881-3e9561ab06fe";

        /// <summary>
        /// <c>Intent.Modelers.Types</c> "Default Implementation" stereotype: the interface member has its body in the
        /// interface, so implementers don't get a copy and don't have to declare it.
        /// </summary>
        public const string DefaultImplementationStereotypeId = "a1f925c2-b961-4e41-9cc9-d9b369fc77a6";

        /// <summary>True for an interface member marked «Default Implementation».</summary>
        public static bool IsDefaultImplementation(this IElement member)
        {
            return member.Stereotypes.Any(x => x.DefinitionId == DefaultImplementationStereotypeId);
        }

        public static bool IsInterface(this ICanBeReferencedType type)
        {
            return type is IElement element && element.SpecializationTypeId == InterfaceTypeId;
        }

        /// <summary>
        /// True for an Interface marked as an existing C# interface with the "C#" stereotype. No file is generated for
        /// it; implementers and members typed as it resolve through the stereotype's Type and Namespace.
        /// </summary>
        public static bool IsExistingCSharpInterface(this IElement element)
        {
            return element.Stereotypes.Any(x => x.DefinitionId == CSharpStereotypeId);
        }

        /// <summary>Interfaces this element implements (or, for an interface, extends) directly.</summary>
        public static IReadOnlyList<IElement> ImplementedInterfaces(this IElement element)
        {
            return element.AssociatedElements
                .Where(x => x.SpecializationTypeId == ImplementsTargetEndTypeId)
                .Select(x => x.TypeReference?.Element)
                .OfType<IElement>()
                .Where(x => x.IsInterface())
                .GroupBy(x => x.Id)
                .Select(x => x.First())
                .ToList();
        }

        /// <summary>The designer folders an element sits in, outermost first.</summary>
        public static string[] FolderNames(this IElement element)
        {
            return element.GetParentPath()
                .Where(x => x.SpecializationType == "Folder")
                .Select(x => x.Name)
                .ToArray();
        }

        /// <summary>Which designer an element's package belongs to, read from the package type.</summary>
        public static HomeDesigner GetHomeDesigner(this IElement element)
        {
            var packageType = element.Package?.SpecializationType ?? string.Empty;
            if (packageType.StartsWith("Domain", StringComparison.OrdinalIgnoreCase)) return HomeDesigner.Domain;
            if (packageType.StartsWith("Services", StringComparison.OrdinalIgnoreCase)) return HomeDesigner.Services;
            if (packageType.StartsWith("Eventing", StringComparison.OrdinalIgnoreCase)) return HomeDesigner.Eventing;
            if (packageType.StartsWith("User Interface", StringComparison.OrdinalIgnoreCase)) return HomeDesigner.UserInterface;
            return HomeDesigner.Unknown;
        }
    }

    public enum HomeDesigner
    {
        Unknown,
        Domain,
        Services,
        Eventing,
        UserInterface
    }
}
