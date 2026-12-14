using System.Text.Json.Nodes;
using Intent.Modules.Common.DriftEngine.Tests.Harness;

namespace Intent.Modules.Common.DriftEngine.Tests.Engine;

/// <summary>Runs every case through the engine and checks the run result against its expect block.</summary>
public class CaseRunTests
{
    public static TheoryData<string> Cases => new(AcceptanceData.Cases.Select(x => x.FullId));

    [Theory]
    [MemberData(nameof(Cases))]
    public void Case_produces_its_expected_result(string fullId)
    {
        var engine = EngineUnderTest.Current;
        if (engine is null)
        {
            Assert.Skip(EngineUnderTest.NotYet);
        }

        var @case = AcceptanceData.Cases.Single(x => x.FullId == fullId);
        if (engine.CannotRun(@case) is { } why)
        {
            Assert.Skip(why);
        }

        // The output folder is one level into the case's own folder, so a file beside it (../Shared/...) is the case's too.
        var caseFolder = Directory.CreateTempSubdirectory("driftengine-case-").FullName;
        var outputFolder = Directory.CreateDirectory(Path.Combine(caseFolder, "app")).FullName;
        try
        {
            foreach (var (path, block) in @case.Files)
            {
                var target = Path.Combine(outputFolder, path);
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.WriteAllText(target, block.Content + "\n");
            }

            var input = new EngineInput(
                @case.Model!,
                outputFolder,
                @case.Meta.Texts("packs").Where(x => AcceptanceData.StockPacks.Contains(x) || HouseExtensions.Find(x) is not null).ToList(),
                @case.Packs.ToList())
            {
                KnownViolations = @case.KnownViolations
            };
            var result = engine.Run(input);

            SchemaSet.Instance.Validate("run-result.schema.json", result).ShouldBeEmpty("The engine's run result must match run-result.schema.json.");
            ExpectComparer.Compare(@case.Expect!, result).ShouldBeEmpty();
            FilesReadAreInScope(result);
        }
        finally
        {
            Directory.Delete(caseFolder, recursive: true);
        }
    }

    /// <summary>
    /// A kept read serves whatever model the next run is given: what the engine keeps with it is worked out from the code
    /// alone. Each case runs first with its model emptied of everything but its Codebase Structure, whose scope the read
    /// depends on, so the rules fill what is kept with no model to read; the case's own model then gives its expected
    /// result over that kept read, and again over what its own run kept.
    /// </summary>
    [Theory]
    [MemberData(nameof(Cases))]
    public void Case_produces_its_expected_result_over_a_read_kept_from_another_model(string fullId)
    {
        var engine = EngineUnderTest.Current;
        if (engine is null)
        {
            Assert.Skip(EngineUnderTest.NotYet);
        }

        var @case = AcceptanceData.Cases.Single(x => x.FullId == fullId);
        if (engine.CannotRun(@case) is { } why)
        {
            Assert.Skip(why);
        }

        var caseFolder = Directory.CreateTempSubdirectory("driftengine-kept-case-").FullName;
        var outputFolder = Directory.CreateDirectory(Path.Combine(caseFolder, "app")).FullName;
        try
        {
            foreach (var (path, block) in @case.Files)
            {
                var target = Path.Combine(outputFolder, path);
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.WriteAllText(target, block.Content + "\n");
            }

            EngineInput Input(JsonNode model) => new(
                model,
                outputFolder,
                @case.Meta.Texts("packs").Where(x => AcceptanceData.StockPacks.Contains(x) || HouseExtensions.Find(x) is not null).ToList(),
                @case.Packs.ToList())
            {
                KnownViolations = @case.KnownViolations,
                KeepCode = true
            };

            var emptied = @case.Model!.DeepClone();
            foreach (var (designer, content) in emptied["designers"]?.AsObject().ToList() ?? [])
            {
                if (designer == "Codebase Structure")
                {
                    continue;
                }

                foreach (var package in (content?["packages"] as JsonArray)?.OfType<JsonObject>() ?? [])
                {
                    package.Remove("elements");
                    package.Remove("associations");
                }
            }

            engine.Run(Input(emptied));
            ExpectComparer.Compare(@case.Expect!, engine.Run(Input(@case.Model!))).ShouldBeEmpty("Over a read kept from a run with another model.");
            ExpectComparer.Compare(@case.Expect!, engine.Run(Input(@case.Model!))).ShouldBeEmpty("Over the read its own run kept.");
        }
        finally
        {
            DriftEngine.ForgetKeptCode(outputFolder);
            Directory.Delete(caseFolder, recursive: true);
        }
    }

    /// <summary>R22: no out-of-scope file is read. The coverage listing says which rows excluded which files.</summary>
    private static void FilesReadAreInScope(JsonNode result)
    {
        var claimsOutOfScope = result.Items("claims")
            .Where(x => x.Text("reason") == "outOfScope")
            .Select(x => x["reading"].Text("shadowFile"))
            .OfType<string>()
            .ToHashSet(StringComparer.Ordinal);
        var read = result.Items("files").Select(x => x.Text("path")!).ToList();

        read.Where(claimsOutOfScope.Contains).ShouldBeEmpty("A file a claim was shadowed by is out of scope, and must never be read.");
    }
}
