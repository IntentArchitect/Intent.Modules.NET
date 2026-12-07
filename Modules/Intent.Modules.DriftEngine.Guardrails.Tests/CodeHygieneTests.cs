using static Intent.Modules.DriftEngine.Guardrails.Tests.Harness.GuardrailsRun;

namespace Intent.Modules.DriftEngine.Guardrails.Tests;

/// <summary>
/// Suppressions Need a Reason, No Placeholders and No Swallowed Exceptions, read from the comments, suppressions and catches
/// every language reader records: C#, Java, Python and TypeScript.
/// </summary>
public class CodeHygieneTests
{
    private static string On(string type) => Rule("hygiene", type, type, new Dictionary<string, string>());

    private static IReadOnlyList<string> Places(Common.DriftEngine.RunResult result, string rule) =>
        result.Of(rule).Select(x => $"{x.Subject.File}:{x.Subject.Line}").ToList();

    [Fact]
    public void A_suppression_without_a_reason_is_a_finding_and_one_with_its_justification_or_a_comment_beside_or_above_it_passes()
    {
        var result = Run(On("Suppressions Need a Reason"),
            ("src/Shop/Orders.cs", """
                using System.Diagnostics.CodeAnalysis;

                namespace Shop;

                public class Orders
                {
                #pragma warning disable CS0618
                    public void A() { }
                #pragma warning restore CS0618
                #pragma warning disable CS0168 // the legacy API has no replacement yet
                    public void B() { }
                    [SuppressMessage("Style", "IDE0060")]
                    public void C(int unused) { }
                    [SuppressMessage("Style", "IDE0060", Justification = "Called by reflection")]
                    public void D(int unused) { }
                    [SuppressMessage("Style", "IDE0060", Justification = "<Pending>")]
                    public void E(int unused) { }
                }
                """),
            ("src/java/Report.java", """
                package shop;

                public class Report {
                    @SuppressWarnings("unchecked")
                    public void a() { }

                    // The legacy list API is raw.
                    @SuppressWarnings("rawtypes")
                    public void b() { }
                }
                """),
            ("src/jobs/report.py", """
                import os  # noqa: F401
                URL = "https://example.com/a/very/long/path"  # noqa: E501  long URL, kept whole
                value = os.getenv("X")  # type: ignore
                """),
            ("src/web/client.ts", """
                // @ts-ignore
                const a: number = 'x';
                // @ts-expect-error the generated client types it as a string
                const b: number = 'y';
                // eslint-disable-next-line no-console -- startup banner
                console.log('up');
                // eslint-disable-next-line no-console
                console.log('down');
                """));

        Places(result, "guardrails/suppressionsNeedAReason").ShouldBe(
        [
            "src/Shop/Orders.cs:7", "src/Shop/Orders.cs:12", "src/Shop/Orders.cs:16",
            "src/java/Report.java:4",
            "src/jobs/report.py:1", "src/jobs/report.py:3",
            "src/web/client.ts:1", "src/web/client.ts:7"
        ]);
        result.Of("guardrails/suppressionsNeedAReason")[0].Message.ShouldStartWith(
            "`#pragma warning disable CS0618` turns a check off without saying why: give the reason in a comment after it or on the line above (or its own justification), or fix what it hides.");
    }

    [Fact]
    public void A_TODO_or_FIXME_comment_and_a_not_implemented_throw_are_findings_but_text_in_a_string_and_an_abstract_method_are_not()
    {
        var result = Run(On("No Placeholders"),
            ("src/Shop/Archive.cs", """
                using System;

                namespace Shop;

                public class Archive
                {
                    // TODO: page the results
                    public void Run() => throw new NotImplementedException();

                    public void Stop()
                    {
                        throw new NotImplementedException("later");
                    }

                    public string Note => "// TODO is only text here";
                }
                """),
            ("src/jobs/exporter.py", """
                from abc import ABC, abstractmethod


                class Exporter(ABC):
                    @abstractmethod
                    def export(self):
                        raise NotImplementedError()

                    def close(self):
                        raise NotImplementedError()  # FIXME: release the file
                """),
            ("src/java/Importer.java", """
                package shop.jobs;

                import org.apache.commons.lang3.NotImplementedException;

                public class Importer {
                    public void run() {
                        throw new NotImplementedException("later");
                    }

                    public void stop() {
                        throw new UnsupportedOperationException("read-only");
                    }
                }
                """),
            ("src/web/load.ts", """
                // FIXME: retry on failure
                export function load(): string {
                    return "// TODO not a comment";
                }
                """));

        Places(result, "guardrails/noPlaceholders").ShouldBe(
        [
            "src/Shop/Archive.cs:7", "src/Shop/Archive.cs:8", "src/Shop/Archive.cs:12",
            "src/java/Importer.java:7",
            "src/jobs/exporter.py:10", "src/jobs/exporter.py:10",
            "src/web/load.ts:1"
        ]);
        result.Of("guardrails/noPlaceholders").Select(x => x.Message[..x.Message.IndexOf(" Rule:", StringComparison.Ordinal)]).ShouldContain(
            "`Stop` throws `NotImplementedException`, so it isn't written yet: implement it.");
    }

    [Fact]
    public void An_empty_catch_is_a_finding_but_one_that_does_something_or_says_why_is_not()
    {
        var result = Run(On("No Swallowed Exceptions"),
            ("src/Shop/Sync.cs", """
                using System;

                namespace Shop;

                public class Sync
                {
                    public void Run()
                    {
                        try { Go(); } catch (Exception) { }
                        try { Go(); } catch (TimeoutException) { /* the next run retries */ }
                        try { Go(); } catch { }
                        try { Go(); } catch (Exception e) { Console.WriteLine(e); }
                    }

                    private void Go() { }
                }
                """),
            ("src/java/Sync.java", """
                package shop;

                public class Sync {
                    public void run() {
                        try { go(); } catch (RuntimeException e) { }
                        try { go(); } catch (IllegalStateException e) { } // expected when stopped
                    }

                    private void go() { }
                }
                """),
            ("src/jobs/sync.py", """
                def run(go):
                    try:
                        go()
                    except ValueError:
                        pass
                    try:
                        go()
                    except KeyError:  # a missing key means nothing to do
                        pass
                """),
            ("src/web/sync.ts", """
                export function run(go: () => void) {
                    try { go(); } catch { }
                    try { go(); } catch (e) {
                        // ignored: best effort
                    }
                }
                """));

        Places(result, "guardrails/noSwallowedExceptions").ShouldBe(
        [
            "src/Shop/Sync.cs:9", "src/Shop/Sync.cs:11",
            "src/java/Sync.java:5",
            "src/jobs/sync.py:4",
            "src/web/sync.ts:2"
        ]);
        result.Of("guardrails/noSwallowedExceptions")[0].Message.ShouldStartWith(
            "This empty catch of `Exception` drops the exception without a word: handle, rethrow or log it, or, if dropping it is right, say why in a comment in the block.");
    }
}
