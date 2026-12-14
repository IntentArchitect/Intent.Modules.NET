using System;
using System.Collections.Generic;
using System.Linq;
using Intent.Metadata.Models;
using Intent.Modelers.UI.Api;

namespace Intent.Modules.Blazor.Api
{
    /// <summary>
    /// Modelers.UI 2.0 replaced the fixed Layout Header/Sider/Body/Footer/Profile Menu element types with one
    /// generic <see cref="RegionModel"/>, a user-named placement point. Which region a Layout's child is, is
    /// therefore a NAME rather than a type, and these are the names this module's layout templates generate for.
    /// <para>
    /// They are not arbitrary: Modelers.UI's upgrade migration retypes each old region in place without renaming
    /// it, and this module's and MudBlazor's seed layouts create them under the same names, so a migrated
    /// application and a newly created one agree. <see cref="Profile"/> is the name
    /// <c>Intent.Blazor.Authentication</c>'s Security stereotype script gives the region it adds.
    /// </para>
    /// <para>
    /// The trade-off of names over types: renaming a region in the designer stops its template matching, and the
    /// output silently disappears rather than failing. Nothing here can detect that — it is the cost of the 2.0
    /// model, not a defect in this lookup.
    /// </para>
    /// </summary>
    public static class LayoutRegions
    {
        public const string Header = "Header";
        public const string Sider = "Sider";
        public const string Body = "Body";
        public const string Footer = "Footer";
        public const string Profile = "Profile";

        /// <summary>
        /// The Regions named <paramref name="regionName"/> that belong to a Layout. Scoping through
        /// <c>GetLayoutModels()</c> matters: Pages, Dialogs and Components host Regions too, and those are not
        /// layout regions no matter what they are called.
        /// <para>
        /// Deliberately NOT an extension method. The template registrations that call it sit under
        /// <c>Intent.Modules.Blazor.Templates.*</c>, and C# only finds extension methods in an ENCLOSING namespace
        /// or an imported one — <c>Intent.Modules.Blazor.Api</c> is a sibling branch, so it would need a using
        /// directive in every registration, which the Software Factory is free to rewrite.
        /// </para>
        /// </summary>
        public static IEnumerable<RegionModel> Named(IDesigner designer, string regionName)
        {
            return designer.GetLayoutModels()
                .SelectMany(layout => layout.Regions)
                .Where(region => string.Equals(region.Name, regionName, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        /// <summary>
        /// One Layout's Region named <paramref name="regionName"/>, or null when it has none. This is the
        /// per-Layout counterpart to <see cref="Named"/>, for a template that already holds its own
        /// <see cref="LayoutModel"/> and only needs to know whether that region is present — what
        /// <c>Model.Header</c>, <c>Model.Sider</c>, <c>Model.Footer</c> and <c>Model.ProfileMenu</c> answered
        /// before 2.0 made the fixed region types one generic Region.
        /// <para>
        /// Static rather than an extension method for the reason given on this class.
        /// </para>
        /// </summary>
        public static RegionModel Of(LayoutModel layout, string regionName)
        {
            return layout.Regions
                .FirstOrDefault(region => string.Equals(region.Name, regionName, StringComparison.OrdinalIgnoreCase));
        }
    }
}
