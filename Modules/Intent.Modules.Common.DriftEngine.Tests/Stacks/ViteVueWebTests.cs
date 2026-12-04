using System.Text.Json.Nodes;
using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;
using Intent.Modules.Common.DriftEngine.Packs;
using Intent.Modules.Common.DriftEngine.Stacks;
using Intent.Modules.Common.DriftEngine.Stacks.TypeScript;
using Intent.Modules.Common.DriftEngine.Tests.Harness;

namespace Intent.Modules.Common.DriftEngine.Tests.Stacks;

/// <summary>
/// A Vite + Vue front end that its Vite plugins shape, which the User Interface designer models, read by the stock stacks alone:
/// vue-router's file-based routing (pages from <c>src/pages</c>, <c>definePage</c> and <c>&lt;route&gt;</c> overrides, a parent
/// page with a child), <c>unplugin-auto-import</c> (its scanned folders and a preset of the app's own module, in scripts and,
/// with <c>vueTemplate</c>, templates), <c>unplugin-vue-markdown</c> pages and components, and Vue Macros' <c>defineModels</c>.
/// The Vite config is out of the Drift Scope, read as configuration. The clean run has no finding, and each planted break is one
/// finding of its claim's kind.
/// </summary>
public class ViteVueWebTests
{
    private static readonly Dictionary<string, string> Code = new()
    {
        ["vite.config.ts"] = """
            import path from 'node:path'
            import Vue from '@vitejs/plugin-vue'
            import AutoImport from 'unplugin-auto-import/vite'
            import Components from 'unplugin-vue-components/vite'
            import Markdown from 'unplugin-vue-markdown/vite'
            import { defineConfig } from 'vite'
            import VueMacros from 'vue-macros/vite'
            import VueRouter from 'vue-router/vite'

            export default defineConfig({
              resolve: {
                alias: { '~/': `${path.resolve(import.meta.dirname, 'src')}/` },
              },
              plugins: [
                VueRouter({
                  extensions: ['.vue', '.md'],
                  dts: 'src/route-map.d.ts',
                }),
                VueMacros({
                  plugins: { vue: Vue({ include: [/\.vue$/, /\.md$/] }) },
                }),
                AutoImport({
                  include: [/\.[jt]sx?$/, /\.vue$/, /\.vue\?vue/, /\.md$/],
                  imports: ['vue', 'vue-router', '@vueuse/core', { './src/api/client': ['fetchTodos'] }],
                  dirs: ['src/composables', 'src/stores'],
                  vueTemplate: true,
                }),
                Components({
                  extensions: ['vue', 'md'],
                  include: [/\.vue$/, /\.vue\?vue/, /\.md$/],
                }),
                Markdown({ headEnabled: true }),
              ],
            })
            """,
        ["tsconfig.json"] = """
            {
              "compilerOptions": {
                "strict": true,
                "paths": { "~/*": ["./src/*"] }
              }
            }
            """,
        ["src/App.vue"] = """
            <script setup lang="ts">
            useHead({ title: () => isDark.value ? 'Dark' : 'Light' })
            </script>

            <template>
              <RouterView />
            </template>
            """,
        ["src/layouts/default.vue"] = """
            <template>
              <main>
                <RouterView />
                <TheFooter />
              </main>
            </template>
            """,
        ["src/components/TheFooter.vue"] = """
            <script setup lang="ts">
            const { t } = useI18n()
            </script>

            <template>
              <nav>
                <button :title="t('button.toggle_dark')" @click="toggleDark()">
                  <div i="carbon-sun dark:carbon-moon" />
                </button>
                <RouterLink to="/about">About</RouterLink>
              </nav>
            </template>
            """,
        ["src/components/TheInput.vue"] = """
            <script setup lang="ts">
            const { modelValue } = defineModels<{
              modelValue: string
            }>()
            </script>

            <template>
              <input v-model="modelValue" type="text">
            </template>
            """,
        ["src/components/Notice.md"] = """
            <script setup lang="ts">
            defineProps<{ tone: string }>()
            </script>

            **Notice:** <span :class="tone">{{ tone }}</span>
            """,
        ["src/composables/dark.ts"] = """
            export const isDark = useDark()
            export const toggleDark = useToggle(isDark)
            """,
        ["src/composables/greeting.ts"] = """
            export function greeting(name: string): string {
              return `Hello, ${name}`
            }
            """,
        ["src/stores/user.ts"] = """
            import { defineStore } from 'pinia'

            export const useUserStore = defineStore('user', () => {
              const savedName = ref('')

              function setNewName(name: string) {
                savedName.value = name
              }

              return { setNewName, savedName }
            })
            """,
        ["src/api/client.ts"] = """
            export async function fetchTodos(): Promise<string[]> {
              return []
            }
            """,
        ["src/pages/index.vue"] = """
            <script setup lang="ts">
            const user = useUserStore()
            const name = ref(user.savedName)
            </script>

            <template>
              <div>
                <p>{{ greeting(name) }} <b>!</b></p>
                <TheInput v-model="name" />
              </div>
            </template>

            <route lang="yaml">
            meta:
              layout: home
            </route>
            """,
        ["src/pages/hi/[name].vue"] = """
            <script setup lang="ts">
            const route = useRoute('/hi/[name]')
            const user = useUserStore()

            watchEffect(() => {
              user.setNewName(route.params.name)
            })
            </script>

            <template>
              <p>{{ user.savedName }}</p>
            </template>
            """,
        ["src/pages/[...all].vue"] = """
            <template>
              <div>Not found</div>
            </template>
            """,
        ["src/pages/users.vue"] = """
            <template>
              <section>
                <RouterView />
              </section>
            </template>
            """,
        ["src/pages/users/[id].vue"] = """
            <script setup lang="ts">
            const id = useRoute().params.id as string
            </script>

            <template>
              <p>{{ id }}</p>
            </template>
            """,
        ["src/pages/help.vue"] = """
            <script setup lang="ts">
            definePage({
              name: 'help',
              path: '/support',
              alias: ['/faq'],
            })
            </script>

            <template>
              <p>Help</p>
            </template>
            """,
        ["src/pages/legacy.vue"] = """
            <script setup lang="ts">
            const todos = ref<string[]>([])
            onMounted(async () => {
              todos.value = await fetchTodos()
            })
            </script>

            <template>
              <ul><li v-for="todo in todos" :key="todo">{{ todo }}</li></ul>
            </template>

            <route>
            {
              // the page's old address, kept for bookmarks
              path: '/old-home',
              name: "legacy",
            }
            </route>
            """,
        ["src/pages/about.md"] = """
            ---
            title: About
            ---

            <script setup lang="ts">
            const user = useUserStore()
            </script>

            # About {{ user.savedName }}

            <Notice tone="info" />

            Pages are `<script setup>` and Markdown:

            ```vue
            <script setup>
            const store = useUserStore()
            </script>
            ```
            """
    };

    private const string Model = """
        {
          "designers": {
            "User Interface": {
              "packages": [{
                "id": "ui", "name": "Shop", "type": "User Interface Package",
                "elements": [
                  { "id": "app", "type": "Layout", "name": "App" },
                  { "id": "layouts", "type": "Folder", "name": "layouts", "children": [
                    { "id": "default-layout", "type": "Layout", "name": "default" }
                  ] },
                  { "id": "pages", "type": "Folder", "name": "pages", "children": [
                    { "id": "index-page", "type": "Page", "name": "index", "stereotypes": { "Page": { "Route": "/" } } },
                    { "id": "hi", "type": "Folder", "name": "hi", "children": [
                      { "id": "hi-page", "type": "Page", "name": "[name]", "stereotypes": { "Page": { "Route": "/hi/{name}" } }, "children": [
                        { "id": "hi-name", "type": "Property", "name": "name", "typeRef": { "type": "string" }, "stereotypes": { "[Route Parameter]": {} } }
                      ] }
                    ] },
                    { "id": "all-page", "type": "Page", "name": "[...all]", "stereotypes": { "Page": { "Route": "/{*all}" } } },
                    { "id": "users-page", "type": "Page", "name": "users", "stereotypes": { "Page": { "Route": "/users" } } },
                    { "id": "users", "type": "Folder", "name": "users", "children": [
                      { "id": "user-page", "type": "Page", "name": "[id]", "stereotypes": { "Page": { "Route": "/users/{id}" } }, "children": [
                        { "id": "user-id", "type": "Property", "name": "id", "typeRef": { "type": "string" }, "stereotypes": { "[Route Parameter]": {} } }
                      ] }
                    ] },
                    { "id": "help-page", "type": "Page", "name": "help", "stereotypes": { "Page": { "Route": "/support, /faq" } } },
                    { "id": "legacy-page", "type": "Page", "name": "legacy", "stereotypes": { "Page": { "Route": "/old-home" } } },
                    { "id": "about-page", "type": "Page", "name": "about", "stereotypes": { "Page": { "Route": "/about" } } }
                  ] },
                  { "id": "components", "type": "Folder", "name": "components", "children": [
                    { "id": "footer", "type": "Component", "name": "TheFooter" },
                    { "id": "input", "type": "Component", "name": "TheInput", "children": [
                      { "id": "input-model", "type": "Property", "name": "modelValue", "typeRef": { "type": "string" }, "stereotypes": { "[Bindable]": {} } }
                    ] },
                    { "id": "notice", "type": "Component", "name": "Notice", "children": [
                      { "id": "notice-tone", "type": "Property", "name": "tone", "typeRef": { "type": "string" } }
                    ] }
                  ] },
                  { "id": "composables", "type": "Folder", "name": "composables", "children": [
                    { "id": "dark", "type": "UI Service", "name": "dark" },
                    { "id": "greeting", "type": "UI Service", "name": "greeting" }
                  ] },
                  { "id": "api", "type": "Folder", "name": "api", "children": [
                    { "id": "client", "type": "UI Service", "name": "client" }
                  ] },
                  { "id": "stores", "type": "Folder", "name": "stores", "children": [
                    { "id": "user-store", "type": "Store", "name": "user", "children": [
                      { "id": "saved-name", "type": "Property", "name": "savedName", "typeRef": { "type": "string" } }
                    ] }
                  ] }
                ]
              }],
              "associations": [
                { "id": "app-dark", "type": "Uses", "source": { "element": "app" }, "target": { "element": "dark" } },
                { "id": "default-footer", "type": "Composition", "source": { "element": "default-layout" }, "target": { "element": "footer" } },
                { "id": "footer-dark", "type": "Uses", "source": { "element": "footer" }, "target": { "element": "dark" } },
                { "id": "footer-about", "type": "Navigation", "source": { "element": "footer" }, "target": { "element": "about-page" } },
                { "id": "index-user", "type": "Uses", "source": { "element": "index-page" }, "target": { "element": "user-store" } },
                { "id": "index-greeting", "type": "Uses", "source": { "element": "index-page" }, "target": { "element": "greeting" } },
                { "id": "index-input", "type": "Composition", "source": { "element": "index-page" }, "target": { "element": "input" } },
                { "id": "hi-user", "type": "Uses", "source": { "element": "hi-page" }, "target": { "element": "user-store" } },
                { "id": "legacy-client", "type": "Uses", "source": { "element": "legacy-page" }, "target": { "element": "client" } },
                { "id": "about-user", "type": "Uses", "source": { "element": "about-page" }, "target": { "element": "user-store" } },
                { "id": "about-notice", "type": "Composition", "source": { "element": "about-page" }, "target": { "element": "notice" } }
              ]
            },
            "Codebase Structure": {
              "packages": [{ "id": "root", "name": "Shop", "type": "Root Folder",
                "stereotypes": {
                  "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] }
                },
                "elements": [
                  { "id": "must-be-modelled", "type": "Must Be Modelled", "name": "Must Be Modelled",
                    "stereotypes": { "Must Be Modelled": { "What": ["Types"], "Filter": "src/**" } } }
                ] }]
            }
          }
        }
        """;

    [Fact]
    public void The_app_the_model_states_is_clean_with_the_stock_stacks()
    {
        var result = Run(Code);

        Errors(result).ShouldBeEmpty(Describe(result));
        foreach (var (element, kind) in new[]
                 {
                     ("app", "component.kind"), ("default-layout", "component.kind"),
                     ("index-page", "component.kind"), ("index-page", "page.route"), ("hi-page", "page.route"), ("all-page", "page.route"),
                     ("users-page", "component.kind"), ("users-page", "page.route"), ("user-page", "page.route"), ("help-page", "page.route"),
                     ("legacy-page", "page.route"), ("about-page", "type.exists"), ("about-page", "component.kind"), ("about-page", "page.route"),
                     ("hi-name", "property.route"), ("hi-name", "member.nullable"), ("user-id", "property.route"),
                     ("input-model", "member.exists"), ("input-model", "member.type"), ("input-model", "property.bindable"),
                     ("notice", "type.exists"), ("notice", "component.kind"), ("notice-tone", "member.type"), ("saved-name", "member.exists")
                 })
        {
            Claim(result, element, kind).Outcome.ShouldBe("verified", $"{element} {kind}\n{Describe(result)}");
        }

        foreach (var (link, kind) in new[]
                 {
                     ("app-dark", "intent.uses"), ("default-footer", "intent.uses"), ("footer-dark", "intent.uses"), ("footer-about", "intent.navigates"),
                     ("index-user", "intent.uses"), ("index-greeting", "intent.uses"), ("index-input", "intent.uses"), ("hi-user", "intent.uses"),
                     ("legacy-client", "intent.uses"), ("about-user", "intent.uses"), ("about-notice", "intent.uses")
                 })
        {
            result.Claims.Where(x => x.Kind == kind && x.Element == link).ShouldAllBe(x => x.Outcome == "verified", $"{link} {kind}\n{Describe(result)}");
            result.Claims.Count(x => x.Kind == kind && x.Element == link).ShouldBeGreaterThan(0, $"{link} {kind}\n{Describe(result)}");
        }
    }

    [Theory]
    [InlineData("src/components/TheFooter.vue", "@click=\"toggleDark()\"", "@click=\"toggleLocale()\"", "claim/intent.uses")]
    [InlineData("src/components/TheInput.vue", "modelValue: string", "modelValue: number", "claim/member.type")]
    [InlineData("src/components/Notice.md", "tone: string", "tone: number", "claim/member.type")]
    [InlineData("src/pages/index.vue", "{{ greeting(name) }}", "{{ name }}", "claim/intent.uses")]
    [InlineData("src/pages/help.vue", "path: '/support'", "path: '/assist'", "claim/page.route")]
    [InlineData("src/pages/legacy.vue", "path: '/old-home'", "path: '/old-house'", "claim/page.route")]
    [InlineData("src/pages/about.md", "const user = useUserStore()", "const user = { savedName: '' }", "claim/intent.uses")]
    [InlineData("src/pages/about.md", "<Notice tone=\"info\" />", "<p>Notice</p>", "claim/intent.uses")]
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
    public void A_page_file_moved_is_a_route_the_model_no_longer_states()
    {
        var code = new Dictionary<string, string>(Code);
        code["src/pages/hey/[name].vue"] = code["src/pages/hi/[name].vue"];
        code.Remove("src/pages/hi/[name].vue");

        var result = Run(code);

        string.Join(", ", Errors(result).Select(x => x.Rule)).ShouldBe("claim/page.route", Describe(result));
        Claim(result, "hi-page", "page.route").Reading?.Value.ShouldBe("hey/{name}", Describe(result));
    }

    [Fact]
    public void Markdown_the_router_doesnt_route_is_no_page()
    {
        var code = new Dictionary<string, string>(Code);
        code["vite.config.ts"] = code["vite.config.ts"].Replace("extensions: ['.vue', '.md'],", "extensions: ['.vue'],");

        var result = Run(code);

        // about.md is now nobody's component: the page isn't in the code, and nothing reads the file. A Markdown component the
        // components folder registers is still one.
        Claim(result, "about-page", "type.exists").Outcome.ShouldBe("contradicted", Describe(result));
        result.Findings.ShouldContain(x => x.Rule == "scope/unread" && x.Subject.File == "src/pages/about.md", Describe(result));
        Claim(result, "notice", "type.exists").Outcome.ShouldBe("verified", Describe(result));
        Claim(result, "notice-tone", "member.type").Outcome.ShouldBe("verified", Describe(result));
    }

    [Fact]
    public void Auto_imports_bind_what_the_scripts_and_templates_use()
    {
        var graph = Read(Code);

        string Imports(string file) => string.Join(", ", graph.Files.Single(x => x.Path == file).Imports.Where(x => x.Module == "#imports").Select(x => $"{x.Target} ({x.File})"));

        Imports("src/App.vue").ShouldBe("src/composables/dark.isDark (src/composables/dark.ts)");
        Imports("src/components/TheFooter.vue").ShouldBe("src/composables/dark.toggleDark (src/composables/dark.ts)");
        // greeting is used only in an interpolation beside an element, which the template's values still give.
        Imports("src/pages/index.vue").ShouldBe("src/composables/greeting.greeting (src/composables/greeting.ts), src/stores/user.useUserStore (src/stores/user.ts)");
        Imports("src/pages/legacy.vue").ShouldBe("src/api/client.fetchTodos (src/api/client.ts)");

        // A Markdown page's script sees them, and a fenced code block in it is text, not code.
        Imports("src/pages/about.md").ShouldBe("src/stores/user.useUserStore (src/stores/user.ts)");
        var about = graph.Types.Single(x => x.Name == "about" && x.Kind == "component");
        about.Members.ShouldNotContain(x => x.Name == "store");
        graph.Files.Single(x => x.Path == "src/pages/about.md").Markup.SelectMany(x => x.DescendantsAndSelf()).Select(x => x.Tag).ShouldBe(["Notice"]);

        // A v-for's alias is the template's own, not a global.
        graph.Files.Single(x => x.Path == "src/pages/legacy.vue").Imports.ShouldNotContain(x => x.Target.EndsWith(".todo", StringComparison.Ordinal));
    }

    [Fact]
    public void Without_vueTemplate_a_template_sees_no_auto_import()
    {
        var code = new Dictionary<string, string>(Code);
        code["vite.config.ts"] = code["vite.config.ts"].Replace("vueTemplate: true,", "vueTemplate: false,");

        var graph = Read(code);

        graph.Files.Single(x => x.Path == "src/components/TheFooter.vue").Imports.ShouldNotContain(x => x.Module == "#imports");
        graph.Files.Single(x => x.Path == "src/App.vue").Imports.Count(x => x.Module == "#imports").ShouldBe(1);
    }

    [Theory]
    [InlineData(null, "{ path: '/a', name: 'x', alias: ['/b', \"/c\"], meta: { title: 'T, U' } }", "/a", "x", "/b,/c")]
    [InlineData("json", "{ \"name\": \"x\", \"path\": \"/a\" }", "/a", "x", "")]
    [InlineData("yaml", "name: x\npath: '/a'\nalias:\n  - /b\n  - \"/c\"\nmeta:\n  layout: home\n", "/a", "x", "/b,/c")]
    [InlineData("yaml", "alias: [/b, '/c']\nmeta:\n  path: /nested\n", null, null, "/b,/c")]
    public void A_route_block_gives_its_page_path_name_and_aliases(string? lang, string content, string? path, string? name, string aliases)
    {
        var read = RouteBlockOf(lang, content);

        read.Path.ShouldBe(path);
        read.Name.ShouldBe(name);
        string.Join(",", read.Aliases).ShouldBe(aliases);
    }

    // ------------------------------------------------------------------ harness

    private static (string? Path, string? Name, IReadOnlyList<string> Aliases) RouteBlockOf(string? lang, string content)
    {
        var type = typeof(TypeScriptExtension).Assembly.GetType("Intent.Modules.Common.DriftEngine.Stacks.Vue.RouteBlock")!;
        var read = ((string?, string?, IReadOnlyList<string>, string?, int))type.GetMethod("Read")!.Invoke(null, [lang, content])!;
        return (read.Item1, read.Item2, read.Item3);
    }

    private static CodeGraph Read(IReadOnlyDictionary<string, string> code)
    {
        var root = Write(code);
        try
        {
            var graph = new CodeGraph();
            var languages = new TypeScriptExtension().Languages.ToList();
            var typescript = languages.Single(x => x is not IClaimingLanguage);
            var markdown = (IClaimingLanguage)languages.Single(x => x is IClaimingLanguage);
            var inScope = code.Keys.Where(x => x.StartsWith("src/", StringComparison.Ordinal)).Order(StringComparer.Ordinal).ToList();
            typescript.Read(root, inScope.Where(typescript.Reads).ToList(), graph, TestContext.Current.CancellationToken);
            var claimed = markdown.Claim(root, inScope.Where(markdown.MayClaim).ToList(), graph).Select(x => x.Path).ToList();
            markdown.Read(root, claimed, graph, TestContext.Current.CancellationToken);
            return graph;
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static List<Finding> Errors(RunResult result) =>
        result.Findings.Where(x => x.Severity is "error" or "warning").ToList();

    private static Claim Claim(RunResult result, string element, string kind) =>
        result.Claims.SingleOrDefault(x => x.Element == element && x.Kind == kind) ?? throw new ShouldAssertException($"No {kind} claim on {element}.\n{Describe(result)}");

    private static string Describe(RunResult result) =>
        "\nClaims:\n" + string.Join("\n", result.Claims.Where(x => x.Outcome != "verified").Select(x => $"  {x.Kind} {x.Element} expected={x.Expected} -> {x.Outcome} {x.Reason} {x.Reading?.Value} {x.Reading?.At?.File}:{x.Reading?.At?.Line} {x.Reading?.Detail}"))
        + "\nFindings:\n" + string.Join("\n", result.Findings.Select(x => $"  {x.Rule} [{x.Severity}] {x.Subject.File}:{x.Subject.Line} {x.Subject.Element} {x.Message}"));

    private static string Write(IReadOnlyDictionary<string, string> code)
    {
        var root = Directory.CreateTempSubdirectory("driftengine-vite-vue-").FullName;
        foreach (var (path, source) in code)
        {
            var full = Path.Combine(root, path);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            File.WriteAllText(full, source);
        }

        return root;
    }

    private static RunResult Run(IReadOnlyDictionary<string, string> code)
    {
        var root = Write(code);
        try
        {
            var designers = FixtureModel.Build(JsonNode.Parse(Model)!, out var references);
            var packs = new[] { "intent.core", "intent.ui" }.Select(x => Pack.Stock(x)!).ToList();
            return DriftEngine.Run(new DriftInput(designers, root, packs, StockExtensions.All) { References = references });
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
