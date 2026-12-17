namespace Intent.Modules.Common.DriftEngine.Tests.Engine;

/// <summary>
/// A Suppression File (rules.md, Known violations): named for its rule element as Intent Architect names an element's own file,
/// and the entry a finding gives in the file's own shape, with its kind and no person or date.
/// </summary>
public class SuppressionFilesTests
{
    [Fact]
    public void A_file_is_named_for_its_rule_and_the_first_eight_characters_of_its_id()
    {
        SuppressionFiles.FileName("Ordering.Domain", "1A2B3C4D-5e6f-7a8b-9c0d-112233445566").ShouldBe("Ordering.Domain__1a2b3c4d.json");
        SuppressionFiles.ShortIdOf("Ordering.Domain__1a2b3c4d.json").ShouldBe("1a2b3c4d");
        // A renamed rule's file keeps its old name, and is still the rule's by its short id.
        SuppressionFiles.ShortIdOf("Old Name__1A2B3C4D.json").ShouldBe("1a2b3c4d");
        SuppressionFiles.ShortIdOf("notes.json").ShouldBeNull();
    }

    [Fact]
    public void A_name_a_file_cant_hold_is_made_one()
    {
        SuppressionFiles.FileName("Api/Handlers", "handlers").ShouldBe("Api_Handlers__handlers.json");
    }

    [Fact]
    public void An_entry_is_one_line_with_its_kind_and_only_the_parts_it_has()
    {
        SuppressionFiles.Entry(new SuppressionEntry(SuppressionKind.KnownViolation, "optin/unmodelled.type", "src/A.cs", "List<A>") { Member = "A" })
            .ShouldBe("""{ "kind": "knownViolation", "rule": "optin/unmodelled.type", "file": "src/A.cs", "member": "A", "key": "List<A>" }""");
        SuppressionFiles.Entry(new SuppressionEntry(SuppressionKind.KnownViolation, "guardrails/contracts", "", "GetOrder") { Member = "" })
            .ShouldBe("""{ "kind": "knownViolation", "rule": "guardrails/contracts", "file": "", "key": "GetOrder" }""");
        SuppressionFiles.Entry(new SuppressionEntry(SuppressionKind.Approval, "guardrails/newPackages", "src/Shop.Api/Shop.Api.csproj", "MediatR")
            {
                Description = "Added the NuGet package `MediatR` 12.4.0.", Reason = "Team standard", ReviewBy = new DateTimeOffset(2027, 3, 1, 0, 0, 0, TimeSpan.Zero)
            })
            .ShouldBe("""{ "kind": "approval", "rule": "guardrails/newPackages", "file": "src/Shop.Api/Shop.Api.csproj", "key": "MediatR", "description": "Added the NuGet package `MediatR` 12.4.0.", "reason": "Team standard", "reviewBy": "2027-03-01" }""");
    }
}
