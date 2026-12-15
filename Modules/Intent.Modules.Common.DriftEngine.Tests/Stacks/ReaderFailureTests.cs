using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;
using Intent.Modules.Common.DriftEngine.Stacks.CSharp;
using Intent.Modules.Common.DriftEngine.Stacks.Java;
using Intent.Modules.Common.DriftEngine.Stacks.Python;
using Intent.Modules.Common.DriftEngine.Stacks.TypeScript;

namespace Intent.Modules.Common.DriftEngine.Tests.Stacks;

/// <summary>
/// A file a language's reader throws on is that file's failure, never the language's: one <c>engine/readerFailed</c> for it,
/// and every other file still read. Each language reads its files together, so each guards every file's part (its parse, its
/// declarations, a body) where it reads it. A file another process holds open, which can't be read, is the failure here.
/// </summary>
public class ReaderFailureTests
{
    public static TheoryData<string> Languages => ["csharp", "typescript", "java", "python"];

    [Theory]
    [MemberData(nameof(Languages))]
    public void A_file_the_reader_throws_on_is_one_failure_and_the_rest_are_read(string language)
    {
        var (extension, read, locked) = language switch
        {
            "csharp" => ((IDriftExtension)new CSharpExtension(),
                ("Orders/Order.cs", "namespace Shop.Orders;\n\npublic class Order { }\n"),
                ("Orders/Invoice.cs", "namespace Shop.Orders;\n\npublic class Invoice { }\n")),
            "typescript" => (new TypeScriptExtension(),
                ("src/order.ts", "export class Order { }\n"),
                ("src/invoice.ts", "export class Invoice { }\n")),
            "java" => (new JavaExtension(),
                ("Order.java", "package shop;\n\npublic class Order { }\n"),
                ("Invoice.java", "package shop;\n\npublic class Invoice { }\n")),
            _ => (new PythonExtension(),
                ("shop/order.py", "class Order:\n    pass\n"),
                ("shop/invoice.py", "class Invoice:\n    pass\n"))
        };

        var root = Directory.CreateTempSubdirectory("driftengine-failure-").FullName;
        try
        {
            foreach (var (path, source) in new[] { read, locked })
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(root, path))!);
                File.WriteAllText(Path.Combine(root, path), source);
            }

            var graph = new CodeGraph();
            using (new FileStream(Path.Combine(root, locked.Item1), FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                extension.Languages.First().Read(root, [read.Item1, locked.Item1], graph, TestContext.Current.CancellationToken);
            }

            graph.Failures.Select(x => x.File).ShouldBe([locked.Item1]);
            graph.Failures.Single().Error.ShouldStartWith("IOException: ");
            graph.Types.ShouldContain(x => x.Name == "Order");
            graph.Types.ShouldNotContain(x => x.Name == "Invoice");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void A_failure_names_the_readers_code_that_threw_not_the_base_librarys()
    {
        var graph = new CodeGraph();

        graph.ReadFile("Shop.cs", () => _ = "List".Substring(0, -1)).ShouldBeFalse();
        graph.ReadFile("Shop.cs", () => throw new InvalidOperationException("second")).ShouldBeFalse();

        var (file, error) = graph.Failures.Single();
        file.ShouldBe("Shop.cs");
        error.ShouldStartWith("ArgumentOutOfRangeException: ");
        error.ShouldContain($"at {typeof(ReaderFailureTests).FullName}");
        error.ShouldNotContain("at System.String");
    }

    [Fact]
    public void A_cancellation_is_never_a_files_failure()
    {
        var graph = new CodeGraph();

        Should.Throw<OperationCanceledException>(() => graph.ReadFile("Shop.cs", () => throw new OperationCanceledException()));

        graph.Failures.ShouldBeEmpty();
    }
}
