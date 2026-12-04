using System.Text.Json.Nodes;
using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Packs;
using Intent.Modules.Common.DriftEngine.Stacks;
using Intent.Modules.Common.DriftEngine.Stacks.TypeScript;
using Intent.Modules.Common.DriftEngine.Tests.Harness;

namespace Intent.Modules.Common.DriftEngine.Tests.Stacks;

/// <summary>
/// A Nuxt 4 app with its Nitro server and a service worker, which the Domain, Services and User Interface designers model, read
/// by the stock stacks alone: TypeScript (interfaces, literal unions and modules as the designers' types, Nuxt's aliases and
/// auto-imports), Nitro's file routes (<c>intent.nitro</c>), and Nuxt's pages, layouts and components on top of Vue's readers
/// (<c>intent.nuxt</c>, <c>intent.vue</c>). The clean run has no finding, and each planted break is one finding of its claim's kind.
/// </summary>
public class NuxtWebTests
{
    private static readonly Dictionary<string, string> Code = new()
    {
        ["nuxt.config.ts"] = """
            export default defineNuxtConfig({
              imports: {
                dirs: ['./composables/masto'],
              },
            })
            """,
        ["shared/types/index.ts"] = """
            export interface AppInfo {
              id: string
              name: string
              vapid_key: string
            }

            export type PaginatorState = 'idle' | 'loading' | 'done' | 'error'

            export type DraftMap = Record<string, AppInfo>

            export type DraftKey = `draft:${string}`
            """,
        ["server/utils/shared.ts"] = """
            const storage = useStorage<AppInfo>('servers')

            export async function listServers(): Promise<string[]> {
              return await storage.getKeys()
            }

            export async function deleteApp(server: string): Promise<void> {
              await storage.removeItem(server)
            }
            """,
        ["server/api/list-servers.ts"] = """
            export default defineEventHandler(async () => {
              return await listServers()
            })
            """,
        ["server/api/[server]/clear.ts"] = """
            export default defineEventHandler(async (event) => {
              const { server } = getRouterParams(event)
              const { key } = getQuery(event)

              if (key !== String(useRuntimeConfig().adminKey))
                return { status: false }

              await deleteApp(server)
              return { status: true }
            })
            """,
        ["server/api/[server]/login.post.ts"] = """
            export default defineEventHandler(async (event) => {
              const { server } = getRouterParams(event)
              const { origin } = await readBody(event)
              return `${server}/${origin}`
            })
            """,
        ["service-worker/types.ts"] = """
            export type NotificationType = 'mention' | 'follow'

            export interface PushPayload {
              title: string
              body: string
              notification_type: NotificationType
            }
            """,
        ["service-worker/web-push-notifications.ts"] = """
            import type { PushPayload } from './types'

            declare const self: ServiceWorkerGlobalScope

            export function onPush(event: PushEvent) {
              const options: PushPayload = event.data!.json()
              event.waitUntil(self.registration.showNotification(options.title, { body: options.body }))
            }
            """,
        ["app/app.vue"] = """
            <template>
              <NuxtLayout>
                <NuxtPage />
              </NuxtLayout>
            </template>
            """,
        ["app/layouts/default.vue"] = """
            <template>
              <div>
                <PwaInstallPrompt />
                <slot />
              </div>
            </template>
            """,
        ["app/pages/[[server]]/@[account]/[status].vue"] = """
            <script setup lang="ts">
            definePageMeta({ name: 'status' })

            const route = useRoute()
            const account = route.params.account as string
            const status = route.params.status as string
            </script>

            <template>
              <StatusCard :id="status" :account="account" />
            </template>
            """,
        ["app/pages/[[server]]/@[account]/index.vue"] = """
            <script setup lang="ts">
            definePageMeta({ name: 'account-index' })

            const account = useRoute().params.account as string
            </script>

            <template>
              <h1>{{ account }}</h1>
            </template>
            """,
        ["app/pages/[...permalink].vue"] = """
            <script setup lang="ts">
            const permalink = useRoute().params.permalink
            </script>

            <template>
              <p>{{ permalink }}</p>
            </template>
            """,
        ["app/components/status/StatusCard.vue"] = """
            <script setup lang="ts">
            interface Meta {
              title: string
            }

            const { id, account, inReplyToId } = defineProps<{
              id: string
              account: string
              inReplyToId?: string
            }>()

            const meta: Meta = { title: id }
            const draft = ref({ params: { inReplyToId: inReplyToId ?? '' } })
            const settings = useUserSettings()
            </script>

            <template>
              <article :class="{ zen: settings.zen }">
                <NuxtLink :to="getStatusRoute(account, id)">{{ meta.title }}</NuxtLink>
                <span>{{ draft.params.inReplyToId }}</span>
                <ModalDurationPicker />
              </article>
            </template>
            """,
        ["app/components/modal/DurationPicker.vue"] = """
            <template>
              <select><option>1 day</option></select>
            </template>
            """,
        ["app/components/pwa/PwaInstallPrompt.client.vue"] = """
            <template>
              <button>Install</button>
            </template>
            """,
        ["app/components/user/UserSignIn.vue"] = """
            <script setup lang="ts">
            interface Meta {
              title: string
            }

            const meta: Meta = { title: 'Sign in' }
            const servers = ref<string[]>([])

            async function load() {
              servers.value = await (globalThis.$fetch as any)('/api/list-servers')
            }
            </script>

            <template>
              <form @submit.prevent="load">{{ meta.title }}</form>
            </template>
            """,
        ["app/composables/masto/routes.ts"] = """
            export function getStatusRoute(account: string, status: string) {
              return useRouter().resolve({
                name: 'status',
                params: { account, status },
              })
            }
            """,
        ["app/composables/users.ts"] = """
            export const currentUserHandle = useLocalStorage<string>('current-user', '')

            export function useUserLocalStorage<T extends object>(key: string, initial: () => T) {
              return useLocalStorage<T>(key, initial())
            }
            """,
        ["app/composables/settings.ts"] = """
            export const userSettings = useUserLocalStorage('settings', () => ({ zen: false }))

            export function useUserSettings() {
              return userSettings
            }
            """,
        ["app/composables/recent.ts"] = """
            export const recentSearches = ref<string[]>([])
            """,
        ["app/composables/command.ts"] = """
            const scopes = ['', 'Actions', 'Navigation'] as const

            export type CommandScopeNames = typeof scopes[number]
            """
    };

    private const string Model = """
        {
          "designers": {
            "Domain": {
              "packages": [{
                "id": "domain", "name": "Elk", "type": "Domain Package",
                "elements": [
                  { "id": "app-info", "type": "Class", "name": "AppInfo", "children": [
                    { "id": "app-info-id", "type": "Attribute", "name": "id", "typeRef": { "type": "string" } },
                    { "id": "app-info-name", "type": "Attribute", "name": "name", "typeRef": { "type": "string" } },
                    { "id": "app-info-vapid", "type": "Attribute", "name": "vapid_key", "typeRef": { "type": "string" } }
                  ] },
                  { "id": "paginator-state", "type": "Enum", "name": "PaginatorState", "children": [
                    { "id": "ps-idle", "type": "Enum-Literal", "name": "idle" },
                    { "id": "ps-loading", "type": "Enum-Literal", "name": "loading" },
                    { "id": "ps-done", "type": "Enum-Literal", "name": "done" },
                    { "id": "ps-error", "type": "Enum-Literal", "name": "error" }
                  ] },
                  { "id": "shared", "type": "Repository", "name": "shared", "children": [
                    { "id": "list-servers-fn", "type": "Operation", "name": "listServers", "typeRef": { "type": "string", "collection": true } },
                    { "id": "delete-app-fn", "type": "Operation", "name": "deleteApp", "children": [
                      { "id": "delete-app-server", "type": "Parameter", "name": "server", "typeRef": { "type": "string" } }
                    ] }
                  ] }
                ]
              }]
            },
            "Services": {
              "packages": [
                {
                  "id": "services", "name": "Elk", "type": "Services Package",
                  "elements": [
                    { "id": "list-servers", "type": "Service", "name": "list-servers", "children": [
                      { "id": "list-servers-op", "type": "Operation", "name": "default", "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "api/list-servers" } } }
                    ] },
                    { "id": "clear", "type": "Service", "name": "clear", "stereotypes": { "Http Service Settings": { "Route": "api/{server}" } }, "children": [
                      { "id": "clear-op", "type": "Operation", "name": "default", "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "clear" } }, "children": [
                        { "id": "clear-server", "type": "Parameter", "name": "server", "typeRef": { "type": "string" }, "stereotypes": { "Parameter Settings": { "Source": "From Route" } } },
                        { "id": "clear-key", "type": "Parameter", "name": "key", "typeRef": { "type": "string" }, "stereotypes": { "Parameter Settings": { "Source": "From Query" } } }
                      ] }
                    ] },
                    { "id": "login", "type": "Service", "name": "login.post", "children": [
                      { "id": "login-op", "type": "Operation", "name": "default", "stereotypes": { "Http Settings": { "Verb": "POST", "Route": "api/{server}/login" } }, "children": [
                        { "id": "login-server", "type": "Parameter", "name": "server", "typeRef": { "type": "string" }, "stereotypes": { "Parameter Settings": { "Source": "From Route" } } },
                        { "id": "login-body", "type": "Parameter", "name": "body", "typeRef": { "type": "object" }, "stereotypes": { "Parameter Settings": { "Source": "From Body" } } }
                      ] }
                    ] },
                    { "id": "push-handler", "type": "Integration Event Handler", "name": "web-push-notifications" },
                    { "id": "notification-type", "type": "Enum", "name": "NotificationType", "children": [
                      { "id": "nt-mention", "type": "Enum-Literal", "name": "mention" },
                      { "id": "nt-follow", "type": "Enum-Literal", "name": "follow" }
                    ] }
                  ]
                },
                {
                  "id": "eventing", "name": "Elk.Eventing.Messages", "type": "Eventing Package",
                  "elements": [
                    { "id": "push-payload", "type": "Message", "name": "PushPayload", "children": [
                      { "id": "push-title", "type": "Property", "name": "title", "typeRef": { "type": "string" } },
                      { "id": "push-body", "type": "Property", "name": "body", "typeRef": { "type": "string" } }
                    ] }
                  ]
                }
              ],
              "associations": [
                { "id": "pi-list", "type": "Perform Invocation", "source": { "element": "list-servers-op" }, "target": { "element": "list-servers-fn" } },
                { "id": "pi-clear", "type": "Perform Invocation", "source": { "element": "clear-op" }, "target": { "element": "delete-app-fn" } },
                { "id": "push-subscribes", "type": "Subscribe Integration Event", "source": { "element": "push-handler" }, "target": { "element": "push-payload" } }
              ]
            },
            "User Interface": {
              "packages": [{
                "id": "ui", "name": "Elk", "type": "User Interface Package",
                "elements": [
                  { "id": "app-layout", "type": "Layout", "name": "app" },
                  { "id": "default-layout", "type": "Layout", "name": "default", "children": [
                    { "id": "default-region", "type": "Region", "name": "default" }
                  ] },
                  { "id": "status-page", "type": "Page", "name": "[status]", "stereotypes": { "Page": { "Route": "/@{account}/{status}, /{server}/@{account}/{status}" } }, "children": [
                    { "id": "status-page-account", "type": "Property", "name": "account", "typeRef": { "type": "string" }, "stereotypes": { "[Route Parameter]": {} } },
                    { "id": "status-page-status", "type": "Property", "name": "status", "typeRef": { "type": "string" }, "stereotypes": { "[Route Parameter]": {} } }
                  ] },
                  { "id": "account-page", "type": "Page", "name": "index", "stereotypes": { "Page": { "Route": "/{server?}/@{account}" } } },
                  { "id": "permalink-page", "type": "Page", "name": "[...permalink]", "stereotypes": { "Page": { "Route": "/{*permalink}" } } },
                  { "id": "status-card", "type": "Component", "name": "StatusCard", "children": [
                    { "id": "status-card-id", "type": "Property", "name": "id", "typeRef": { "type": "string" } },
                    { "id": "status-card-account", "type": "Property", "name": "account", "typeRef": { "type": "string" } },
                    { "id": "status-card-reply", "type": "Property", "name": "inReplyToId", "typeRef": { "type": "string", "nullable": true } },
                    { "id": "status-card-meta", "type": "Contract", "name": "Meta", "children": [
                      { "id": "status-card-meta-title", "type": "Property", "name": "title", "typeRef": { "type": "string" } }
                    ] }
                  ] },
                  { "id": "duration-picker", "type": "Component", "name": "DurationPicker" },
                  { "id": "install-prompt", "type": "Component", "name": "PwaInstallPrompt.client" },
                  { "id": "sign-in", "type": "Component", "name": "UserSignIn", "children": [
                    { "id": "sign-in-meta", "type": "Contract", "name": "Meta", "children": [
                      { "id": "sign-in-meta-title", "type": "Property", "name": "title", "typeRef": { "type": "string" } }
                    ] }
                  ] },
                  { "id": "routes", "type": "UI Service", "name": "routes" },
                  { "id": "settings", "type": "Store", "name": "settings", "stereotypes": { "Persisted": {} } },
                  { "id": "users", "type": "Store", "name": "users", "stereotypes": { "Persisted": {} } },
                  { "id": "recent", "type": "Store", "name": "recent" },
                  { "id": "command-scopes", "type": "Enum", "name": "CommandScopeNames", "children": [
                    { "id": "scope-empty", "type": "Enum-Literal", "name": "Empty", "value": "''" },
                    { "id": "scope-actions", "type": "Enum-Literal", "name": "Actions" },
                    { "id": "scope-navigation", "type": "Enum-Literal", "name": "Navigation" }
                  ] }
                ]
              }],
              "associations": [
                { "id": "default-install", "type": "Composition", "source": { "element": "default-layout" }, "target": { "element": "install-prompt" } },
                { "id": "status-card-use", "type": "Composition", "source": { "element": "status-page" }, "target": { "element": "status-card" } },
                { "id": "card-picker", "type": "Composition", "source": { "element": "status-card" }, "target": { "element": "duration-picker" } },
                { "id": "card-navigates", "type": "Navigation", "source": { "element": "status-card" }, "target": { "element": "status-page" } },
                { "id": "card-settings", "type": "Uses", "source": { "element": "status-card" }, "target": { "element": "settings" } },
                { "id": "card-routes", "type": "Uses", "source": { "element": "status-card" }, "target": { "element": "routes" } },
                { "id": "sign-in-lists", "type": "Call Service Operation Action", "source": { "element": "sign-in" }, "target": { "element": "list-servers-op" } }
              ]
            },
            "Codebase Structure": {
              "packages": [{ "id": "root", "name": "Elk", "type": "Root Folder",
                "stereotypes": {
                  "Drift Scope": { "Entries": [ { "Glob": "app/**\nserver/**\nshared/**\nservice-worker/**", "Scope": "In" } ] }
                },
                "elements": [
                  { "id": "must-be-modelled", "type": "Must Be Modelled", "name": "Must Be Modelled",
                    "stereotypes": { "Must Be Modelled": { "What": ["Types"], "Filter": "shared/**\nserver/**" } } }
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
                     ("app-info", "type.kind"), ("paginator-state", "type.kind"), ("paginator-state", "enum.literals"), ("shared", "type.kind"),
                     ("list-servers", "type.kind"), ("list-servers-op", "member.exists"), ("list-servers-op", "endpoint.exists"), ("list-servers-op", "operation.verb"),
                     ("list-servers-op", "operation.route"), ("clear", "service.route"), ("clear-op", "operation.route"), ("clear-op", "operation.parameters"),
                     ("clear-server", "parameter.source"), ("clear-key", "parameter.source"), ("login-op", "operation.verb"), ("login-body", "parameter.source"),
                     ("push-handler", "type.kind"), ("notification-type", "type.kind"), ("push-payload", "type.kind"),
                     ("app-layout", "component.kind"), ("default-layout", "component.kind"), ("default-region", "region.outlet"),
                     ("status-page", "component.kind"), ("status-page", "page.route"), ("account-page", "page.route"), ("permalink-page", "page.route"),
                     ("status-page-account", "property.route"),
                     ("status-card-id", "member.exists"), ("status-card-reply", "member.exists"), ("status-card-reply", "property.route"),
                     ("status-card-meta", "type.exists"), ("sign-in-meta", "type.exists"),
                     ("settings", "store.persisted"), ("users", "store.persisted"),
                     ("command-scopes", "enum.literals")
                 })
        {
            Claim(result, element, kind).Outcome.ShouldBe("verified", $"{element} {kind}\n{Describe(result)}");
        }

        foreach (var (link, kind) in new[]
                 {
                     ("pi-list", "intent.invokes"), ("pi-clear", "intent.invokes"), ("push-subscribes", "subscription.handler"),
                     ("default-install", "intent.uses"), ("status-card-use", "intent.uses"), ("card-picker", "intent.uses"), ("card-navigates", "intent.navigates"),
                     ("card-settings", "intent.uses"), ("card-routes", "intent.uses"), ("sign-in-lists", "intent.invokes")
                 })
        {
            result.Claims.Where(x => x.Kind == kind && x.Element == link).ShouldAllBe(x => x.Outcome == "verified", $"{link} {kind}\n{Describe(result)}");
            result.Claims.Count(x => x.Kind == kind && x.Element == link).ShouldBeGreaterThan(0, $"{link} {kind}\n{Describe(result)}");
        }
    }

    [Theory]
    [InlineData("shared/types/index.ts", "'idle' | 'loading' | 'done' | 'error'", "'idle' | 'loading' | 'done'", "claim/enum.literals")]
    [InlineData("shared/types/index.ts", "vapid_key: string", "vapid_key: number", "claim/member.type")]
    [InlineData("server/api/[server]/clear.ts", "const { key } = getQuery(event)", "const { key } = getRouterParams(event)", "claim/parameter.source")]
    [InlineData("server/api/list-servers.ts", "return await listServers()", "return []", "claim/intent.invokes")]
    [InlineData("server/api/list-servers.ts", "})", "})\n\nexport interface ServerList {\n  servers: string[]\n}", "optin/unmodelled.type")]
    [InlineData("service-worker/web-push-notifications.ts", "const options: PushPayload = event.data!.json()", "const options = event.data!.json() as { title: string, body: string }", "claim/subscription.handler")]
    [InlineData("app/pages/[[server]]/@[account]/[status].vue", "<StatusCard :id=\"status\" :account=\"account\" />", "<p>{{ status }}</p>", "claim/intent.uses")]
    [InlineData("app/components/status/StatusCard.vue", "<ModalDurationPicker />", "<DurationPicker />", "claim/intent.uses")]
    [InlineData("app/composables/masto/routes.ts", "name: 'status'", "name: 'account-index'", "claim/intent.navigates")]
    [InlineData("app/components/status/StatusCard.vue", "const settings = useUserSettings()", "const settings = { zen: false }", "claim/intent.uses")]
    [InlineData("app/components/status/StatusCard.vue", "  account: string\n  inReplyToId?: string", "  account: string\n  inReplyToId?: number", "claim/member.type")]
    [InlineData("app/components/user/UserSignIn.vue", "'/api/list-servers'", "'/api/servers'", "claim/intent.invokes")]
    [InlineData("app/composables/users.ts", "return useLocalStorage<T>(key, initial())", "return ref<T>(initial())", "claim/store.persisted")]
    [InlineData("app/composables/command.ts", "['', 'Actions', 'Navigation']", "['Actions', 'Navigation']", "claim/enum.literals")]
    public void A_planted_break_is_one_finding_of_its_kind(string file, string from, string to, string rule)
    {
        // The planted text is written with \n; the sources are raw strings, so they carry whatever line endings git checked
        // this file out with.
        var code = Code.ToDictionary(x => x.Key, x => x.Value.ReplaceLineEndings("\n"));
        code[file].IndexOf(from, StringComparison.Ordinal).ShouldBeGreaterThanOrEqualTo(0);
        code[file] = code[file].Replace(from, to);

        var result = Run(code);

        var errors = Errors(result);
        errors.Count.ShouldBe(1, Describe(result));
        errors[0].Rule.ShouldBe(rule, Describe(result));
    }

    [Fact]
    public void A_page_its_route_middleware_guards_has_no_security_to_read()
    {
        var code = new Dictionary<string, string>(Code);
        code["app/pages/[[server]]/@[account]/index.vue"] = code["app/pages/[[server]]/@[account]/index.vue"]
            .Replace("definePageMeta({ name: 'account-index' })", "definePageMeta({ name: 'account-index', middleware: 'auth' })");
        var model = Model.Replace("\"stereotypes\": { \"Page\": { \"Route\": \"/{server?}/@{account}\" } }", "\"stereotypes\": { \"Page\": { \"Route\": \"/{server?}/@{account}\" }, \"Secured\": {} }");
        model.ShouldNotBe(Model);

        var result = Run(code, model);

        // Whether the auth middleware secures the page is the app's own convention: no stock reader says, so a house rule has to.
        Errors(result).Count.ShouldBe(1, Describe(result));
        Errors(result)[0].Rule.ShouldBe("claim/security");
        Claim(result, "account-page", "security").Reason.ShouldBe("noRule", Describe(result));
        Claim(result, "status-page", "security").Outcome.ShouldBe("verified", Describe(result));
    }

    [Fact]
    public void Nuxts_auto_imports_and_aliases_bind_what_the_code_uses()
    {
        var code = new Dictionary<string, string>(Code)
        {
            ["app/components/user/UserBadge.vue"] = """
                <script setup lang="ts">
                import { currentUserHandle } from '~/composables/users'
                </script>

                <template>
                  <span>{{ currentUserHandle }} {{ getStatusRoute('a', 'b').href }}</span>
                </template>
                """
        };
        var graph = Read(code);

        string Imports(string file) => string.Join(", ", graph.Files.Single(x => x.Path == file).Imports.Select(x => $"{x.Target} ({x.File})"));

        // A server route sees server/utils, and shared/ on both sides; the app sees its composables, the folders the config adds,
        // and what an alias names.
        Imports("server/api/list-servers.ts").ShouldBe("server/utils/shared.listServers (server/utils/shared.ts)");
        Imports("server/utils/shared.ts").ShouldBe("shared/types/index.AppInfo (shared/types/index.ts)");
        Imports("app/components/user/UserBadge.vue").ShouldBe(
            "app/composables/users.currentUserHandle (app/composables/users.ts), app/composables/masto/routes.getStatusRoute (app/composables/masto/routes.ts)");

        // What a service worker uses is never auto-imported: Nuxt doesn't build it.
        graph.Files.Single(x => x.Path == "service-worker/web-push-notifications.ts").Imports.ShouldAllBe(x => x.Module != "#imports");

        // The handler a route file exports is the module's method `default`, and its call reaches the auto-imported function.
        var handler = graph.Types.Single(x => x.Kind == "module" && x.Name == "list-servers").Members.Single(x => x.Name == "default");
        handler.Calls.Single(x => x.Name == "listServers").Target?.Member.Name.ShouldBe("listServers");
    }

    // ------------------------------------------------------------------ harness

    private static CodeGraph Read(IReadOnlyDictionary<string, string> code)
    {
        var root = Write(code);
        try
        {
            var graph = new CodeGraph();
            var language = new TypeScriptExtension().Languages.First();
            language.Read(root, code.Keys.Where(x => language.Reads(x) && !x.StartsWith("nuxt.config", StringComparison.Ordinal)).Order(StringComparer.Ordinal).ToList(), graph, TestContext.Current.CancellationToken);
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
        result.Claims.SingleOrDefault(x => x.Element == element && x.Kind == kind) ?? throw new ShouldAssertException($"No {kind} claim on {element}.");

    private static string Describe(RunResult result) =>
        "\nClaims:\n" + string.Join("\n", result.Claims.Where(x => x.Outcome != "verified").Select(x => $"  {x.Kind} {x.Element} expected={x.Expected} -> {x.Outcome} {x.Reason} {x.Reading?.Value} {x.Reading?.At?.File}:{x.Reading?.At?.Line} {x.Reading?.Detail}"))
        + "\nFindings:\n" + string.Join("\n", result.Findings.Select(x => $"  {x.Rule} [{x.Severity}] {x.Subject.File}:{x.Subject.Line} {x.Subject.Element} {x.Message}"));

    private static string Write(IReadOnlyDictionary<string, string> code)
    {
        var root = Directory.CreateTempSubdirectory("driftengine-nuxt-web-").FullName;
        foreach (var (path, source) in code)
        {
            var full = Path.Combine(root, path);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            File.WriteAllText(full, source);
        }

        return root;
    }

    private static RunResult Run(IReadOnlyDictionary<string, string> code, string? model = null)
    {
        var root = Write(code);
        try
        {
            var designers = FixtureModel.Build(JsonNode.Parse(model ?? Model)!, out var references);
            var packs = new[] { "intent.core", "intent.domain", "intent.services", "intent.ui" }.Select(x => Pack.Stock(x)!).ToList();
            return DriftEngine.Run(new DriftInput(designers, root, packs, StockExtensions.All) { References = references });
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
