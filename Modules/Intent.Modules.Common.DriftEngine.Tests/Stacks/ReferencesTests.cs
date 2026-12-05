using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;
using Intent.Modules.Common.DriftEngine.Stacks.CSharp;
using Intent.Modules.Common.DriftEngine.Stacks.Java;
using Intent.Modules.Common.DriftEngine.Stacks.Python;
using Intent.Modules.Common.DriftEngine.Stacks.TypeScript;

namespace Intent.Modules.Common.DriftEngine.Tests.Stacks;

/// <summary>
/// The names code refers to in every language the engine reads (<see cref="FileNode.References"/>), and what they may stand
/// for through the file's imports (<see cref="CodeGraph.QualifiedNames"/>): types where only a type can be, chains of names
/// up to a call, and bare calls. What a banned API or a dependency restriction reads, whatever the language.
/// </summary>
public class ReferencesTests
{
    [Fact]
    public void Java_names_types_creations_annotations_catches_chains_and_bare_calls()
    {
        var (graph, file) = Read(new JavaExtension().Languages.Single(), "src/main/java/com/shop/OrderService.java", """
            package com.shop.orders;

            import java.util.Date;
            import java.util.concurrent.*;
            import static java.lang.Math.abs;

            @Service
            public class OrderService extends BaseService implements Auditable {
                private final List<Order> orders = new ArrayList<>();

                public void run() throws IOException {
                    System.out.println("x");
                    Date now = new Date();
                    long n = abs(-1);
                    Executors.newFixedThreadPool(2).submit(() -> {});
                    try { } catch (IllegalStateException | IllegalArgumentException e) { }
                }
            }
            """);

        var references = file.References.Select(x => (x.Text, x.IsType)).ToList();
        references.ShouldContain(("Service", true));
        references.ShouldContain(("BaseService", true));
        references.ShouldContain(("Auditable", true));
        references.ShouldContain(("List", true));
        references.ShouldContain(("Order", true));
        references.ShouldContain(("ArrayList", true));
        references.ShouldContain(("IOException", true));
        references.ShouldContain(("System.out.println", false));
        references.ShouldContain(("Date", true));
        references.ShouldContain(("abs", false));
        references.ShouldContain(("Executors.newFixedThreadPool", false));
        references.ShouldContain(("IllegalStateException", true));
        references.ShouldContain(("IllegalArgumentException", true));
        // A call's result is no name, and an import refers to nothing.
        references.ShouldNotContain(x => x.Text.EndsWith("submit"));
        references.ShouldNotContain(x => x.Text.StartsWith("java."));

        NamesOf(graph, file, "System.out.println").ShouldContain("java.lang.System.out.println");
        NamesOf(graph, file, "Date").ShouldContain("java.util.Date");
        NamesOf(graph, file, "abs").ShouldContain("java.lang.Math.abs");
        NamesOf(graph, file, "Executors.newFixedThreadPool").ShouldContain("java.util.concurrent.Executors.newFixedThreadPool");
    }

    [Fact]
    public void Python_names_annotations_bases_excepts_attribute_chains_and_bare_calls()
    {
        var (graph, file) = Read(new PythonExtension().Languages.Single(), "app/repo.py", """
            import os
            import numpy as np
            from datetime import datetime
            from subprocess import run as sh


            class Repo(BaseRepo, metaclass=ABCMeta):
                @staticmethod
                def load(path: Path) -> Optional[Order]:
                    os.system("ls")
                    data = np.array([1])
                    eval("1")
                    sh(["ls"])
                    print(datetime.now().year)
                    try:
                        pass
                    except ValueError:
                        pass
            """);

        var references = file.References.Select(x => (x.Text, x.IsType)).ToList();
        references.ShouldContain(("BaseRepo", true));
        references.ShouldContain(("staticmethod", false));
        references.ShouldContain(("Path", true));
        references.ShouldContain(("Optional", true));
        references.ShouldContain(("Order", true));
        references.ShouldContain(("os.system", false));
        references.ShouldContain(("np.array", false));
        references.ShouldContain(("eval", false));
        references.ShouldContain(("sh", false));
        references.ShouldContain(("datetime.now", false));
        references.ShouldContain(("ValueError", true));
        references.ShouldNotContain(x => x.Text == "datetime.now.year" || x.Text == "ABCMeta" || x.Text == "data");

        NamesOf(graph, file, "np.array").ShouldContain("numpy.array");
        NamesOf(graph, file, "sh").ShouldContain("subprocess.run");
        NamesOf(graph, file, "datetime.now").ShouldContain("datetime.datetime.now");
        NamesOf(graph, file, "eval").ShouldContain("builtins.eval");
    }

    [Fact]
    public void TypeScript_names_types_heritage_creations_property_chains_and_bare_calls()
    {
        var (graph, file) = Read(new TypeScriptExtension().Languages.First(), "src/app/order.service.ts", """
            import { HttpClient } from '@angular/common/http';
            import * as fs from 'fs';

            @Injectable()
            export class OrderService extends BaseService implements OnInit {
              constructor(private http: HttpClient) { super(); }

              load(): Observable<Order[]> {
                console.log('x');
                const data = fs.readFileSync('a');
                eval('1');
                const d = new Date();
                return this.http.get<Order[]>('/api');
              }
            }
            """);

        var references = file.References.Select(x => (x.Text, x.IsType)).ToList();
        references.ShouldContain(("Injectable", false));
        references.ShouldContain(("BaseService", true));
        references.ShouldContain(("OnInit", true));
        references.ShouldContain(("HttpClient", true));
        references.ShouldContain(("Observable", true));
        references.ShouldContain(("Order", true));
        references.ShouldContain(("console.log", false));
        references.ShouldContain(("fs.readFileSync", false));
        references.ShouldContain(("eval", false));
        references.ShouldContain(("Date", true));
        // A chain through this is no name another module declares.
        references.ShouldNotContain(x => x.Text.Contains("http.get"));

        NamesOf(graph, file, "HttpClient").ShouldContain("@angular/common/http.HttpClient");
        NamesOf(graph, file, "fs.readFileSync").ShouldContain("fs.readFileSync");
    }

    [Fact]
    public void A_CSharp_method_called_by_its_bare_name_is_named_through_a_static_import()
    {
        var (graph, file) = Read(new CSharpExtension().Languages.Single(), "Shop.cs", """
            using static System.Console;

            namespace Shop;

            public class Greeter
            {
                public void Greet() => WriteLine(nameof(Greet));
            }
            """);

        file.References.Select(x => x.Text).ShouldContain("WriteLine");
        file.References.Select(x => x.Text).ShouldNotContain("nameof");
        NamesOf(graph, file, "WriteLine").ShouldContain("System.Console.WriteLine");
    }

    private static IReadOnlyList<string> NamesOf(CodeGraph graph, FileNode file, string text) =>
        graph.QualifiedNames(file, file.References.First(x => x.Text == text));

    private static (CodeGraph Graph, FileNode File) Read(ILanguage language, string path, string source)
    {
        var root = Directory.CreateTempSubdirectory("driftengine-references-").FullName;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(root, path))!);
            File.WriteAllText(Path.Combine(root, path), source);
            var graph = new CodeGraph();
            language.Read(root, [path], graph, TestContext.Current.CancellationToken);
            var file = graph.Files.Single(x => x.Path == path);
            _ = file.References;
            return (graph, file);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
