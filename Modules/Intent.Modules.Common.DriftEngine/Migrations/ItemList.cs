using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using Intent.IArchitect.Agent.Persistence.Model.Common;
using Intent.Persistence.V2;

namespace Intent.Modules.Common.DriftEngine.Migrations
{
    /// <summary>
    /// A stereotype property's item list: its rows, each a stereotype of its own. Intent.Persistence.SDK's V2 interfaces have no
    /// item lists (1.0.3, the latest; the platform's <c>IStereotypePropertyPersistable</c> has only <c>Value</c>), so the rows are
    /// reached through the concrete property the client's V2 wrapper holds as <c>Inner</c>. The only place the migration uses
    /// the concrete persistence classes.
    /// </summary>
    internal static class ItemList
    {
        private static readonly JsonSerializerOptions DisplayOptions = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

        /// <summary>The property's rows; none when it holds no list.</summary>
        public static IReadOnlyList<ItemListRow> Rows(IStereotypePropertyPersistable property) =>
            (Inner(property).ItemList ?? new List<StereotypePersistable>()).Select(x => new ItemListRow(x)).ToList();

        /// <summary>Adds a row last, and sets the property's value to its rows' labels, which is all the designer keeps there.</summary>
        public static void Append(IStereotypePropertyPersistable property, string definitionId, string name, string packageId, string packageName,
            IEnumerable<(string Id, string Name, string Value)> values, Func<ItemListRow, string> label)
        {
            var inner = Inner(property);
            inner.ItemList ??= new List<StereotypePersistable>();
            inner.ItemList.Add(new StereotypePersistable
            {
                DefinitionId = definitionId,
                Name = name,
                DefinitionPackageId = packageId,
                DefinitionPackageName = packageName,
                Properties = values.Select(x => new StereotypePropertyPersistable { DefinitionId = x.Id, Name = x.Name, Value = x.Value }).ToList()
            });
            property.Value = JsonSerializer.Serialize(inner.ItemList.Select(x => label(new ItemListRow(x))).ToArray(), DisplayOptions);
        }

        /// <summary>
        /// The concrete property behind the V2 wrapper. A client whose wrapper holds none can't give the rows, and reading none would
        /// lose them, so that throws, and the migration leaves the Drift Check in place.
        /// </summary>
        private static StereotypePropertyPersistable Inner(IStereotypePropertyPersistable property) =>
            property.GetType().GetProperty("Inner")?.GetValue(property) as StereotypePropertyPersistable
            ?? throw new InvalidOperationException($"Intent Architect gave the stereotype property '{property.Name}' as {property.GetType().FullName}, which holds no item list to read.");
    }

    /// <summary>A row of an item list.</summary>
    internal sealed class ItemListRow
    {
        private readonly StereotypePersistable _row;

        internal ItemListRow(StereotypePersistable row) => _row = row;

        /// <summary>A property's value, by its definition id or else its name; null when blank.</summary>
        public string Value(string id, string name) =>
            _row.Properties?.FirstOrDefault(x => x.DefinitionId == id || x.Name == name)?.Value is { } value && !string.IsNullOrWhiteSpace(value) ? value.Trim() : null;
    }
}
