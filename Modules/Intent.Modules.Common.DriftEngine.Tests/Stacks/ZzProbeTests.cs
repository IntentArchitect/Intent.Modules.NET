using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Stacks.CSharp;

namespace Intent.Modules.Common.DriftEngine.Tests.Stacks;

// Throwaway probe: delete before finishing.
public class ZzProbeTests
{
    [Fact]
    public void Probe()
    {
        var root = Directory.CreateTempSubdirectory("probe-").FullName;
        Directory.CreateDirectory(Path.Combine(root, "src"));
        File.WriteAllText(Path.Combine(root, "src", "A.cs"), """
            namespace Boards.Domain;
            public class Card { }
            public class Board { public List<Card> Cards { get; } = []; }
            public class BoardNotifier(Board board)
            {
                private readonly Board _field = board;
                public async Task Notify(string id)
                {
                    var size = board.Cards.Count;
                    await Task.Delay(size);
                }
                public int Count() => board.Cards.Count;
                public int Count2() => _field.Cards.Count;
                public int Count3(Board b) => b.Cards.Count;
            }
            """);
        var graph = new CodeGraph();
        var language = new CSharpExtension().Languages.First();
        language.Read(root, ["src/A.cs"], graph, TestContext.Current.CancellationToken);
        var lines = new List<string>();
        foreach (var member in graph.Types.Single(x => x.Name == "BoardNotifier").Members)
        {
            lines.Add($"{member.Name} kind={member.Kind}");
            foreach (var read in member.Body?.Reads ?? [])
            {
                lines.Add($"  read {read.Text} known={read.IsKnown} types={string.Join(",", read.Types.Select(x => x.Text))}");
            }
        }

        File.WriteAllLines(Path.Combine(Path.GetTempPath(), "driftprobe.txt"), lines);
    }
}
