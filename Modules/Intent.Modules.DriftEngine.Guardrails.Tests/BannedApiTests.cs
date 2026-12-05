using Intent.Modules.DriftEngine.Guardrails.Tests.Harness;
using static Intent.Modules.DriftEngine.Guardrails.Tests.Harness.GuardrailsRun;

namespace Intent.Modules.DriftEngine.Guardrails.Tests;

/// <summary>
/// Banned API: the types and members a rule element bans are found where the code names them, through what its imports and
/// its project's implicit usings let it name, and each finding says what to use instead.
/// </summary>
public class BannedApiTests
{
    private const string Rule = "guardrails/bannedApi";

    private const string Project = """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <ImplicitUsings>enable</ImplicitUsings>
          </PropertyGroup>
        </Project>
        """;

    private const string Order = """
        using System.Runtime.Serialization.Formatters.Binary;

        namespace Shop.Domain;

        public class Order
        {
            private readonly BinaryFormatter _formatter = new BinaryFormatter();

            public DateTime Placed { get; private set; }

            public void Place(Task saving)
            {
                Placed = DateTime.Now;
                saving.Wait();
            }
        }
        """;

    private static readonly (string, string)[] Code =
    [
        ("src/Domain/Shop.Domain.csproj", Project),
        ("src/Domain/Order.cs", Order)
    ];

    [Fact]
    public void A_banned_member_is_found_through_the_projects_implicit_usings_with_what_to_use_instead()
    {
        var result = Run(Banned("System.DateTime.Now", "TimeProvider", "The clock is injected"), Code);
        var finding = result.Of(Rule).ShouldHaveSingleItem();
        finding.Subject.File.ShouldBe("src/Domain/Order.cs");
        finding.Subject.Line.ShouldBe(13);
        finding.Severity.ShouldBe("error");
        finding.Message.ShouldStartWith(
            "`DateTime.Now` uses `System.DateTime.Now`, which is banned here: use `TimeProvider` instead. Rule: `No DateTime.Now` on `src` (The clock is injected).");
        finding.Message.ShouldContain("\"member\": \"Order.Place\", \"key\": \"System.DateTime.Now\"");
    }

    [Fact]
    public void A_banned_type_bans_every_place_the_code_names_it()
    {
        var result = Run(Banned("System.Runtime.Serialization.Formatters.Binary.BinaryFormatter", null, null), Code);
        // The field's type and the creation, on one line: one finding, as the rule's key and place are the same.
        result.Of(Rule).Select(x => x.Subject.Line).ShouldBe([7]);
    }

    [Fact]
    public void An_instance_member_is_found_through_the_type_the_reader_knows_its_receiver_is()
    {
        var result = Run(Banned("System.Threading.Tasks.Task.Wait", null, null), Code);
        var finding = result.Of(Rule).ShouldHaveSingleItem();
        finding.Subject.Line.ShouldBe(14);
        finding.Message.ShouldStartWith("`Task.Wait` uses `System.Threading.Tasks.Task.Wait`, which is banned here.");
    }

    [Fact]
    public void The_codes_own_type_of_the_name_is_not_the_librarys()
    {
        var result = Run(Banned("System.Console.WriteLine", null, null),
            ("src/Domain/Shop.Domain.csproj", Project),
            ("src/Domain/Console.cs", "namespace Shop.Domain;\n\npublic static class Console\n{\n    public static void WriteLine(string text) { }\n}\n"),
            ("src/Domain/Report.cs", "namespace Shop.Domain;\n\npublic class Report\n{\n    public void Print() => Console.WriteLine(\"done\");\n}\n"));
        result.Of(Rule).ShouldBeEmpty();
    }

    [Fact]
    public void A_namespace_entry_doesnt_make_every_name_its_import_brings_in_banned()
    {
        // A namespace is a Dependency Restriction's: File.ReadAllText could be any imported namespace's File.
        var result = Run(Banned("System.IO", null, null),
            ("src/Domain/Shop.Domain.csproj", Project),
            ("src/Domain/Loader.cs", "using System.IO;\n\nnamespace Shop.Domain;\n\npublic class Loader\n{\n    public string Load() => File.ReadAllText(\"a\") + System.IO.Path.GetTempPath();\n}\n"));
        // Only the name written with the namespace is its.
        result.Of(Rule).Select(x => x.Message).ShouldHaveSingleItem().ShouldStartWith("`System.IO.Path.GetTempPath` uses `System.IO`");
    }

    [Fact]
    public void An_exception_naming_the_member_keeps_its_uses_out()
    {
        var result = Run(Banned("System.DateTime.Now", null, null, """
            { "id": "clock", "type": "Rule Exception", "name": "Exception", "stereotypes": { "Rule Exception": { "Match": "Order.Place", "Reason": "The one place the time is read" } } }
            """), Code);
        result.Of(Rule).ShouldBeEmpty();
        result.Findings.ShouldNotContain(x => x.Rule == "optin/staleException");
    }

    [Theory]
    [InlineData("", "it bans nothing. List the types and members it bans in its APIs, fully qualified, one per line, such as System.DateTime.Now.")]
    [InlineData("DateTime.Now()\\nSystem..Now", "its API `System..Now` isn't a type's or member's qualified name, such as System.DateTime.Now. Correct it in its APIs.")]
    public void APIs_it_cant_use_are_a_configuration_error_on_the_rule(string apis, string why)
    {
        var result = Run(Banned(apis, null, null), Code);
        var invalid = result.Findings.Single(x => x.Rule == "config/ruleInvalid");
        invalid.Subject.Element.ShouldBe("no-datetime-now");
        invalid.Message.ShouldBe($"The `No DateTime.Now` on `src` rule can't run: {why}");
    }

    [Fact]
    public void In_Java_a_member_of_java_lang_is_found_as_written()
    {
        var result = Run(Banned("java.lang.System.out", "a Logger", null),
            ("src/main/java/com/shop/OrderService.java", """
                package com.shop;

                public class OrderService {
                    public void place() {
                        System.out.println("placed");
                    }
                }
                """));
        var finding = result.Of(Rule).ShouldHaveSingleItem();
        finding.Subject.Line.ShouldBe(5);
        finding.Message.ShouldStartWith("`System.out.println` uses `java.lang.System.out`, which is banned here: use a Logger instead.");
    }

    [Fact]
    public void In_Python_a_builtin_called_by_its_bare_name_and_a_module_function_are_found()
    {
        var result = Run(Banned("eval\\nos.system", null, null),
            ("src/app/run.py", """
                import os


                def run(code: str) -> None:
                    eval(code)
                    os.system("ls")
                """));
        result.Of(Rule).Select(x => (x.Subject.Line, x.Message.Split(',')[0])).ShouldBe(
        [
            (5, "`eval` uses `eval`"),
            (6, "`os.system` uses `os.system`")
        ]);
    }

    [Fact]
    public void In_TypeScript_a_global_and_a_module_are_found()
    {
        var result = Run(Banned("console.log\\nmoment", null, null),
            ("src/web/src/clock.ts", """
                import moment from 'moment';

                export function now(): string {
                  console.log('now');
                  return moment().format();
                }
                """));
        result.Of(Rule).Select(x => (x.Subject.Line, x.Message.Split(',')[0])).ShouldBe(
        [
            (4, "`console.log` uses `console.log`"),
            (5, "`moment` uses `moment`")
        ]);
    }

    private static string Banned(string apis, string? instead, string? reason, string exceptions = "")
    {
        var settings = new Dictionary<string, string> { ["APIs"] = apis.Replace("\\n", "\n") };
        if (instead is not null)
        {
            settings["Use Instead"] = instead;
        }

        if (reason is not null)
        {
            settings["Reason"] = reason;
        }

        return Folder("src", GuardrailsRun.Rule("no-datetime-now", "Banned API", "No DateTime.Now", settings, exceptions));
    }
}
