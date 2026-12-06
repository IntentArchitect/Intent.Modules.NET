using System.Text.Json.Nodes;
using System.Xml.Linq;

namespace Intent.Modules.DriftEngine.Guardrails.Tests.Harness;

/// <summary>
/// A designer given as fixture JSON (as the engine's test model reads it) written as Intent metadata: a <c>.pkg.config</c>
/// per package and an element file per top-level element, its children inline, so a test can commit it as the base.
/// </summary>
internal static class MetadataFiles
{
    /// <param name="folder">The designer's folder: <c>intent/Ordering/Intent.Metadata/Services</c>.</param>
    /// <param name="designer">The designer's fixture JSON: its <c>packages</c>, each with its <c>elements</c>.</param>
    public static void Write(string folder, JsonNode designer)
    {
        foreach (var package in designer["packages"]!.AsArray().Select(x => x!))
        {
            var id = package["id"]!.GetValue<string>();
            var name = package["name"]!.GetValue<string>();
            var packageFolder = Path.Combine(folder, name);
            Save(Path.Combine(packageFolder, $"{name}.pkg.config"),
                new XElement("package", new XAttribute("id", id), new XAttribute("type", package["type"]?.GetValue<string>() ?? "Services Package"),
                    new XElement("name", name), Stereotypes(package)));
            foreach (var element in package["elements"]?.AsArray().Select(x => x!) ?? [])
            {
                var type = element["type"]!.GetValue<string>();
                var file = Path.Combine(packageFolder, "Elements", type, $"{element["name"]!.GetValue<string>()}__{element["id"]!.GetValue<string>()}.xml");
                var root = Element("class", element);
                root.Add(new XElement("parentFolderId", id));
                Save(file, root);
            }
        }
    }

    private static XElement Element(string tag, JsonNode element)
    {
        var xml = new XElement(tag, new XAttribute("id", element["id"]!.GetValue<string>()), new XAttribute("type", element["type"]!.GetValue<string>()),
            new XElement("name", element["name"]!.GetValue<string>()));
        if (element["typeRef"] is { } typeRef)
        {
            xml.Add(TypeReference("typeReference", typeRef));
        }

        xml.Add(Stereotypes(element));
        if (element["children"] is JsonArray { Count: > 0 } children)
        {
            xml.Add(new XElement("children", children.Select(x => Element("element", x!))));
        }

        return xml;
    }

    /// <summary>A type reference: an element's id, or a primitive's as the engine's test model names it (<c>type-definition:string</c>).</summary>
    private static XElement TypeReference(string tag, JsonNode typeRef)
    {
        var typeId = typeRef["element"]?.GetValue<string>() ?? $"type-definition:{typeRef["type"]!.GetValue<string>()}";
        return new XElement(tag,
            new XElement("typeId", typeId),
            typeRef["type"] is { } name ? new XElement("typeName", name.GetValue<string>()) : null,
            new XElement("isNullable", typeRef["nullable"]?.GetValue<bool>() == true ? "true" : "false"),
            new XElement("isCollection", typeRef["collection"]?.GetValue<bool>() == true ? "true" : "false"),
            typeRef["arguments"] is JsonArray arguments
                ? new XElement("genericTypeParameters", arguments.Select(x => TypeReference("genericTypeParameter", x!)))
                : null);
    }

    /// <summary>Its stereotypes, each property by name; several element references as their ids, comma separated.</summary>
    private static XElement Stereotypes(JsonNode node) =>
        new("stereotypes", (node["stereotypes"]?.AsObject() ?? []).Select(stereotype =>
            new XElement("stereotype", new XAttribute("name", stereotype.Key),
                new XElement("properties", (stereotype.Value?.AsObject() ?? []).Select(property =>
                    new XElement("property", new XAttribute("name", property.Key), new XAttribute("display", property.Key),
                        new XAttribute("value", property.Value switch
                        {
                            JsonArray refs => string.Join(",", refs.Select(x => x!["ref"]!.GetValue<string>())),
                            JsonObject reference => reference["ref"]!.GetValue<string>(),
                            { } scalar => scalar.ToString(),
                            null => ""
                        })))))));

    private static void Save(string file, XElement root)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        new XDocument(new XDeclaration("1.0", "utf-8", null), root).Save(file);
    }
}
