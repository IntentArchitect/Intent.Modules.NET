namespace Intent.Modules.Common.DriftEngine.Tests.Engine;

/// <summary>
/// A known violations list's file (rules.md, Known violations): named for its rule element as Intent Architect names an
/// element's own file, read leniently, and written one violation per line in a fixed order, so a change to it reads as lines
/// removed or moved.
/// </summary>
public class KnownViolationListTests
{
    [Fact]
    public void A_list_is_named_for_its_rule_and_the_first_eight_characters_of_its_id()
    {
        KnownViolationList.FileName("Ordering.Domain", "1A2B3C4D-5e6f-7a8b-9c0d-112233445566").ShouldBe("Ordering.Domain__1a2b3c4d.json");
        KnownViolationList.ShortIdOf("Ordering.Domain__1a2b3c4d.json").ShouldBe("1a2b3c4d");
        // A renamed rule's list keeps its old name, and is still the rule's by its short id.
        KnownViolationList.ShortIdOf("Old Name__1A2B3C4D.json").ShouldBe("1a2b3c4d");
        KnownViolationList.ShortIdOf("notes.json").ShouldBeNull();
    }

    [Fact]
    public void A_name_a_file_cant_hold_is_made_one()
    {
        KnownViolationList.FileName("Api/Handlers", "handlers").ShouldBe("Api_Handlers__handlers.json");
    }

    [Fact]
    public void Its_violations_are_written_one_per_line_by_file_member_rule_and_key()
    {
        var text = KnownViolationList.Write([
            new KnownViolation("optin/unmodelled.type", "src/B.cs", "B", "B"),
            new KnownViolation("optin/unmodelled.interaction", "src/A.cs", "A.Run", "_mediator.Send"),
            new KnownViolation("optin/unmodelled.type", "src/A.cs", "A", "List<A>")
        ]);

        text.ShouldBe("""
            {
              "violations": [
                { "rule": "optin/unmodelled.type", "file": "src/A.cs", "member": "A", "key": "List<A>" },
                { "rule": "optin/unmodelled.interaction", "file": "src/A.cs", "member": "A.Run", "key": "_mediator.Send" },
                { "rule": "optin/unmodelled.type", "file": "src/B.cs", "member": "B", "key": "B" }
              ]
            }

            """.Replace("\r\n", "\n"));
        KnownViolationList.Read(text).Count.ShouldBe(3);
        KnownViolationList.Write([]).ShouldBe("{\n  \"violations\": []\n}\n");
    }

    [Fact]
    public void A_line_without_its_member_is_read_with_none()
    {
        var read = KnownViolationList.Read("""{ "violations": [ { "rule": "optin/unmodelled.type", "file": "src/B.cs", "key": "B" }, ] }""");
        read.ShouldBe([new KnownViolation("optin/unmodelled.type", "src/B.cs", "", "B")]);
    }

    [Theory]
    [InlineData("not json", "it isn't JSON")]
    [InlineData("""{ "violation": [] }""", "it has no `violations` array")]
    [InlineData("""{ "violations": [ { "rule": "optin/unmodelled.type", "file": "src/B.cs" } ] }""", "violation 1 has no `key` text")]
    public void A_list_that_isnt_one_says_why(string text, string why)
    {
        Should.Throw<FormatException>(() => KnownViolationList.Read(text)).Message.ShouldStartWith(why);
    }
}
