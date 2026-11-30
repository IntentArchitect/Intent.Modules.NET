using System.Text.Json.Nodes;
using Intent.Modules.Common.DriftEngine.Packs;
using Intent.Modules.Common.DriftEngine.Stacks;
using Intent.Modules.Common.DriftEngine.Tests.Harness;

namespace Intent.Modules.Common.DriftEngine.Tests.Stacks;

/// <summary>
/// A plain Nitro server (a <c>nitro.config.ts</c>, no Nuxt) whose file routes the Services designer models, read by the stock
/// stacks alone: an index file with only a method suffix (<c>api/system/dept/.post.ts</c>), the unnamed catch-all
/// (<c>routes/[...].ts</c>), a handler that sets an error status on its failure path, and a Content-Type it sets itself.
/// The clean run has no finding, and each planted break is one finding of its claim's kind.
/// </summary>
public class NitroServerTests
{
    private static readonly Dictionary<string, string> Code = new()
    {
        ["nitro.config.ts"] = """
            import { defineNitroConfig } from 'nitropack/config'

            export default defineNitroConfig({
              errorHandler: '~/error',
            })
            """,
        ["api/system/dept/.post.ts"] = """
            import { eventHandler, readBody } from 'h3'

            export default eventHandler(async (event) => {
              const body = await readBody(event)
              return { ok: true, body }
            })
            """,
        ["routes/[...].ts"] = """
            import { defineEventHandler } from 'h3'

            export default defineEventHandler(() => {
              return '<h1>Mock service is running</h1>'
            })
            """,
        ["api/auth/login.post.ts"] = """
            import { defineEventHandler, readBody, setResponseStatus } from 'h3'

            export default defineEventHandler(async (event) => {
              const { password, username } = await readBody(event)
              if (!password || !username) {
                setResponseStatus(event, 400)
                return { error: 'Username and password are required' }
              }

              return { username }
            })
            """,
        ["api/demo/bigint.ts"] = """
            import { eventHandler, setHeader } from 'h3'

            export default eventHandler(async (event) => {
              const data = '{ "id": 123456789012345678901234567890 }'
              setHeader(event, 'Content-Type', 'application/json')
              return data
            })
            """,
    };

    private const string Model = """
        {
          "designers": {
            "Services": {
              "packages": [{
                "id": "services", "name": "backend", "type": "Services Package",
                "elements": [
                  { "id": "dept-create", "type": "Service", "name": ".post", "children": [
                    { "id": "dept-create-op", "type": "Operation", "name": "default", "stereotypes": { "Http Settings": { "Verb": "POST", "Route": "api/system/dept" } }, "children": [
                      { "id": "dept-create-body", "type": "Parameter", "name": "body", "typeRef": { "type": "object" }, "stereotypes": { "Parameter Settings": { "Source": "From Body" } } }
                    ] }
                  ] },
                  { "id": "fallback", "type": "Service", "name": "[...]", "children": [
                    { "id": "fallback-op", "type": "Operation", "name": "default", "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "{*_}" } }, "children": [
                      { "id": "fallback-rest", "type": "Parameter", "name": "_", "typeRef": { "type": "string" }, "stereotypes": { "Parameter Settings": { "Source": "From Route" } } }
                    ] }
                  ] },
                  { "id": "login", "type": "Service", "name": "login.post", "children": [
                    { "id": "login-op", "type": "Operation", "name": "default", "stereotypes": { "Http Settings": { "Verb": "POST", "Route": "api/auth/login", "Success Response Code": "200 (OK)" } }, "children": [
                      { "id": "login-body", "type": "Parameter", "name": "body", "typeRef": { "type": "object" }, "stereotypes": { "Parameter Settings": { "Source": "From Body" } } }
                    ] }
                  ] },
                  { "id": "bigint", "type": "Service", "name": "bigint", "children": [
                    { "id": "bigint-op", "type": "Operation", "name": "default", "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "api/demo/bigint", "Return Type Mediatype": "application/json" } } }
                  ] }
                ]
              }]
            },
            "Codebase Structure": {
              "packages": [{ "id": "root", "name": "backend", "type": "Root Folder",
                "stereotypes": { "Drift Scope": { "Entries": [
                  { "Glob": "api/**", "Scope": "In" }, { "Glob": "routes/**", "Scope": "In" }, { "Glob": "nitro.config.ts", "Scope": "Context", "Reason": "Composition root" }
                ] } } }]
            }
          }
        }
        """;

    [Fact]
    public void The_server_the_model_states_is_clean_with_the_stock_stacks()
    {
        var result = Run(Code);

        Errors(result).ShouldBeEmpty(Describe(result));
        foreach (var (element, kind) in new[]
                 {
                     ("dept-create-op", "operation.verb"), ("dept-create-op", "operation.route"), ("dept-create-body", "parameter.source"),
                     ("fallback-op", "operation.route"), ("fallback-op", "operation.parameters"), ("fallback-rest", "parameter.source"),
                     ("login-op", "operation.status"), ("bigint-op", "operation.mediaType")
                 })
        {
            Claim(result, element, kind).Outcome.ShouldBe("verified", $"{element} {kind}\n{Describe(result)}");
        }
    }

    [Theory]
    [InlineData("api/system/dept/.post.ts", "const body = await readBody(event)", "const { body } = getQuery(event)", "claim/parameter.source")]
    [InlineData("api/auth/login.post.ts", "return { username }", "setResponseStatus(event, 201)\n  return { username }", "claim/operation.status")]
    [InlineData("api/demo/bigint.ts", "'Content-Type', 'application/json'", "'Content-Type', 'text/plain'", "claim/operation.mediaType")]
    public void A_planted_break_is_one_finding_of_its_kind(string file, string from, string to, string rule)
    {
        var code = new Dictionary<string, string>(Code);
        code[file].IndexOf(from, StringComparison.Ordinal).ShouldBeGreaterThanOrEqualTo(0);
        code[file] = code[file].Replace(from, to);

        var result = Run(code);

        var errors = Errors(result);
        errors.Count.ShouldBe(1, Describe(result));
        errors[0].Rule.ShouldBe(rule, Describe(result));
    }

    [Fact]
    public void A_route_file_renamed_off_the_index_changes_its_route()
    {
        var code = new Dictionary<string, string>(Code);
        code["api/system/dept/create.post.ts"] = code["api/system/dept/.post.ts"];
        code.Remove("api/system/dept/.post.ts");

        var result = Run(code);

        Claim(result, "dept-create-op", "operation.route").Outcome.ShouldNotBe("verified", Describe(result));
    }

    // ------------------------------------------------------------------ harness

    private static List<Finding> Errors(RunResult result) =>
        result.Findings.Where(x => x.Severity is "error" or "warning").ToList();

    private static Claim Claim(RunResult result, string element, string kind) =>
        result.Claims.SingleOrDefault(x => x.Element == element && x.Kind == kind) ?? throw new ShouldAssertException($"No {kind} claim on {element}.\n{Describe(result)}");

    private static string Describe(RunResult result) =>
        "\nClaims:\n" + string.Join("\n", result.Claims.Where(x => x.Outcome != "verified").Select(x => $"  {x.Kind} {x.Element} expected={x.Expected} -> {x.Outcome} {x.Reason} {x.Reading?.Value} {x.Reading?.At?.File}:{x.Reading?.At?.Line} {x.Reading?.Detail}"))
        + "\nFindings:\n" + string.Join("\n", result.Findings.Select(x => $"  {x.Rule} [{x.Severity}] {x.Subject.File}:{x.Subject.Line} {x.Subject.Element} {x.Message}"));

    private static RunResult Run(IReadOnlyDictionary<string, string> code, string? model = null)
    {
        var root = Directory.CreateTempSubdirectory("driftengine-nitro-server-").FullName;
        try
        {
            foreach (var (path, source) in code)
            {
                var full = Path.Combine(root, path);
                Directory.CreateDirectory(Path.GetDirectoryName(full)!);
                File.WriteAllText(full, source);
            }

            var designers = FixtureModel.Build(JsonNode.Parse(model ?? Model)!, out var references);
            var packs = new[] { "intent.core", "intent.services" }.Select(x => Pack.Stock(x)!).ToList();
            return DriftEngine.Run(new DriftInput(designers, root, packs, StockExtensions.All) { References = references });
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
