using System.Text.Json.Nodes;
using Intent.Modules.Common.DriftEngine.Packs;
using Intent.Modules.Common.DriftEngine.Stacks;
using Intent.Modules.Common.DriftEngine.Tests.Harness;

namespace Intent.Modules.Common.DriftEngine.Tests.Stacks;

/// <summary>
/// A pnpm workspace's shared Vue packages, which the User Interface designer models, read by the stock stacks alone: imports of
/// a workspace package's name resolve through its package.json <c>exports</c>, imports through barrels (<c>export * from</c>,
/// <c>export { default as X } from './x.vue'</c>, <c>export type { A as B } from</c>) reach the file declaring what they name,
/// and a module that re-exports a library's API under its own names is a module. The clean run has no finding, and each
/// planted break is one finding of its claim's kind.
/// </summary>
public class WorkspaceMonorepoTests
{
    private static readonly Dictionary<string, string> Code = new()
    {
        ["stores/package.json"] = """
            { "name": "@acme/stores", "exports": { ".": { "types": "./src/index.ts", "default": "./dist/index.mjs" } } }
            """,
        ["stores/src/index.ts"] = """
            export * from './modules';
            """,
        ["stores/src/modules/index.ts"] = """
            export * from './access';
            """,
        ["stores/src/modules/access.ts"] = """
            import { defineStore } from 'pinia';

            export const useAccessStore = defineStore('core-access', {
              state: () => ({ accessToken: null as null | string }),
            });
            """,
        ["form/package.json"] = """
            { "name": "@acme/form", "exports": { ".": "./src/index.ts" } }
            """,
        ["form/src/index.ts"] = """
            export type { FormSchema as AcmeFormSchema } from './types';
            """,
        ["form/src/types.ts"] = """
            export interface FormSchema {
              fieldName: string;
            }

            export interface FormField {
              name: string;
            }

            export interface FormCommonConfig<TValues extends object = object, TField = FormField> {
              disabled: boolean;
            }

            export interface UploadFileParams {
              file: string;
            }
            """,
        ["form/src/components/form-field-array.vue"] = """
            <script setup lang="ts">
            import type { FormCommonConfig, FormField } from '../types';

            defineProps<{
              commonConfig: FormCommonConfig;
              fields: Array<FormField>;
            }>();
            </script>
            """,
        ["form/src/components/resize.vue"] = """
            <script setup lang="ts">
            import type { PropType } from 'vue';

            defineProps({
              stickSize: { type: Number, default: 8 },
              isActive: { type: Boolean, default: false },
              labels: { type: Array as PropType<string[]>, default: () => [] },
              size: [String, Number],
            });
            </script>
            """,
        ["form/src/upload.ts"] = """
            import type { UploadFileParams } from './types';

            export function uploadFile({ file }: UploadFileParams): string {
              return file;
            }
            """,
        ["layouts/package.json"] = """
            { "name": "@acme/layouts", "exports": { ".": { "types": "./src/index.ts" } } }
            """,
        ["layouts/src/index.ts"] = """
            export * from './basic';
            """,
        ["layouts/src/basic/index.ts"] = """
            export { default as BasicLayout } from './layout.vue';
            """,
        ["layouts/src/basic/widgets/index.ts"] = """
            export { default as SidebarCollapseButton } from './sidebar-collapse-button.vue';
            """,
        ["layouts/src/basic/widgets/sidebar-collapse-button.vue"] = """
            <script setup lang="ts">
            import type { AcmeFormSchema } from '@acme/form';

            defineProps<{ schema: AcmeFormSchema }>();
            </script>

            <template>
              <button>collapse</button>
            </template>
            """,
        ["layouts/src/basic/layout.vue"] = """
            <script setup lang="ts">
            import { useAccessStore } from '@acme/stores';

            import LayoutContent from './content.vue';
            import { SidebarCollapseButton } from './widgets';

            const accessStore = useAccessStore();
            </script>

            <template>
              <aside :title="accessStore.accessToken ?? ''">
                <SidebarCollapseButton :schema="{ fieldName: 'a' }" />
              </aside>
              <LayoutContent />
            </template>
            """,
        ["layouts/src/basic/content.vue"] = """
            <template>
              <main>
                <RouterView />
              </main>
            </template>
            """,
        ["layouts/src/router.ts"] = """
            import { createRouter, createWebHistory } from 'vue-router';

            import Shell from './shell.vue';

            export const router = createRouter({
              history: createWebHistory(),
              routes: [
                {
                  path: '/',
                  component: Shell,
                  children: [{ path: 'detail/:id', component: () => import('./detail.vue') }],
                },
              ],
            });
            """,
        ["layouts/src/shell.vue"] = """
            <script setup lang="ts">
            import { BasicLayout } from './basic';
            </script>

            <template>
              <BasicLayout />
            </template>
            """,
        ["layouts/src/detail.vue"] = """
            <script setup lang="ts">
            import { useRoute } from 'vue-router';

            const route = useRoute();
            const id = route.params?.id as string;
            </script>

            <template>
              <p>{{ id }}</p>
            </template>
            """,
        ["layouts/src/login/code-login.vue"] = """
            <script setup lang="ts">
            import Title from './title.vue';
            </script>

            <template>
              <div>
                <Title>
                  <slot name="title">Welcome back</slot>
                  <template #desc>
                    <span>
                      <slot name="subTitle">Enter your code</slot>
                    </span>
                  </template>
                </Title>
              </div>
            </template>
            """,
        ["layouts/src/login/title.vue"] = """
            <template>
              <h2><slot></slot></h2>
              <p><slot name="desc"></slot></p>
            </template>
            """,
        ["layouts/src/table/basic.vue"] = """
            <script setup lang="ts">
            interface RowType {
              id: number;
            }

            defineProps<{ rows: RowType[] }>();
            </script>
            """,
        ["layouts/src/table/edit.vue"] = """
            <script setup lang="ts">
            interface RowType {
              name: string;
            }

            defineProps<{ rows: RowType[] }>();
            </script>
            """,
        ["layouts/src/adapter/ui.ts"] = """
            export { DialogPlugin as dialog, MessagePlugin as message } from 'some-ui-library';
            """,
    };

    private const string Model = """
        {
          "designers": {
            "User Interface": {
              "packages": [{
                "id": "ui", "name": "packages", "type": "User Interface Package",
                "elements": [
                  { "id": "stores", "type": "Folder", "name": "stores", "children": [
                    { "id": "stores-src", "type": "Folder", "name": "src", "children": [
                      { "id": "stores-modules", "type": "Folder", "name": "modules", "children": [
                        { "id": "access", "type": "Store", "name": "access" }
                      ] }
                    ] }
                  ] },
                  { "id": "form", "type": "Folder", "name": "form", "children": [
                    { "id": "form-src", "type": "Folder", "name": "src", "children": [
                      { "id": "form-types", "type": "Folder", "name": "types", "children": [
                        { "id": "form-schema", "type": "Contract", "name": "FormSchema", "children": [
                          { "id": "form-schema-field", "type": "Property", "name": "fieldName", "typeRef": { "type": "string" } }
                        ] },
                        { "id": "form-field", "type": "Contract", "name": "FormField", "children": [
                          { "id": "form-field-name", "type": "Property", "name": "name", "typeRef": { "type": "string" } }
                        ] },
                        { "id": "common-config", "type": "Contract", "name": "FormCommonConfig", "children": [
                          { "id": "common-config-disabled", "type": "Property", "name": "disabled", "typeRef": { "type": "bool" } }
                        ] },
                        { "id": "upload-params", "type": "Contract", "name": "UploadFileParams", "children": [
                          { "id": "upload-params-file", "type": "Property", "name": "file", "typeRef": { "type": "string" } }
                        ] }
                      ] },
                      { "id": "form-components", "type": "Folder", "name": "components", "children": [
                        { "id": "field-array", "type": "Component", "name": "form-field-array", "children": [
                          { "id": "field-array-config", "type": "Property", "name": "commonConfig", "typeRef": { "element": "common-config", "arguments": [{ "type": "object" }, { "type": "object" }] } },
                          { "id": "field-array-fields", "type": "Property", "name": "fields", "typeRef": { "element": "form-field", "collection": true } }
                        ] },
                        { "id": "resize", "type": "Component", "name": "resize", "children": [
                          { "id": "resize-stick", "type": "Property", "name": "stickSize", "typeRef": { "type": "int" } },
                          { "id": "resize-active", "type": "Property", "name": "isActive", "typeRef": { "type": "bool" } },
                          { "id": "resize-labels", "type": "Property", "name": "labels", "typeRef": { "type": "string", "collection": true } },
                          { "id": "resize-size", "type": "Property", "name": "size", "typeRef": { "type": "object" } }
                        ] }
                      ] },
                      { "id": "upload", "type": "Utility", "name": "upload", "children": [
                        { "id": "upload-file", "type": "Operation", "name": "uploadFile", "typeRef": { "type": "string" }, "children": [
                          { "id": "upload-file-params", "type": "Parameter", "name": "params", "typeRef": { "element": "upload-params" } }
                        ] }
                      ] }
                    ] }
                  ] },
                  { "id": "layouts", "type": "Folder", "name": "layouts", "children": [
                    { "id": "layouts-src", "type": "Folder", "name": "src", "children": [
                      { "id": "shell", "type": "Layout", "name": "shell" },
                      { "id": "detail", "type": "Page", "name": "detail", "stereotypes": { "Page": { "Route": "/detail/{id}" } }, "children": [
                        { "id": "detail-id", "type": "Property", "name": "id", "typeRef": { "type": "string" }, "stereotypes": { "Route Parameter": {} } }
                      ] },
                      { "id": "login", "type": "Folder", "name": "login", "children": [
                        { "id": "code-login", "type": "Component", "name": "code-login", "children": [
                          { "id": "code-login-title", "type": "Region", "name": "title" },
                          { "id": "code-login-subtitle", "type": "Region", "name": "subTitle" }
                        ] },
                        { "id": "title", "type": "Component", "name": "title", "children": [
                          { "id": "title-default", "type": "Region", "name": "default" },
                          { "id": "title-desc", "type": "Region", "name": "desc" }
                        ] }
                      ] },
                      { "id": "table", "type": "Folder", "name": "table", "children": [
                        { "id": "table-basic-folder", "type": "Folder", "name": "basic", "children": [
                          { "id": "basic-row", "type": "Contract", "name": "RowType", "children": [
                            { "id": "basic-row-id", "type": "Property", "name": "id", "typeRef": { "type": "int" } }
                          ] }
                        ] },
                        { "id": "table-edit-folder", "type": "Folder", "name": "edit", "children": [
                          { "id": "edit-row", "type": "Contract", "name": "RowType", "children": [
                            { "id": "edit-row-name", "type": "Property", "name": "name", "typeRef": { "type": "string" } }
                          ] }
                        ] },
                        { "id": "table-basic", "type": "Component", "name": "basic", "children": [
                          { "id": "table-basic-rows", "type": "Property", "name": "rows", "typeRef": { "element": "basic-row", "collection": true } }
                        ] },
                        { "id": "table-edit", "type": "Component", "name": "edit", "children": [
                          { "id": "table-edit-rows", "type": "Property", "name": "rows", "typeRef": { "element": "edit-row", "collection": true } }
                        ] }
                      ] },
                      { "id": "basic", "type": "Folder", "name": "basic", "children": [
                        { "id": "layout", "type": "Layout", "name": "layout" },
                        { "id": "content", "type": "Component", "name": "content" },
                        { "id": "widgets", "type": "Folder", "name": "widgets", "children": [
                          { "id": "collapse", "type": "Component", "name": "sidebar-collapse-button", "children": [
                            { "id": "collapse-schema", "type": "Property", "name": "schema", "typeRef": { "element": "form-schema" } }
                          ] }
                        ] }
                      ] },
                      { "id": "adapter", "type": "Folder", "name": "adapter", "children": [
                        { "id": "ui-adapter", "type": "UI Service", "name": "ui" }
                      ] }
                    ] }
                  ] }
                ]
              }],
              "associations": [
                { "id": "layout-collapse", "type": "Composition", "source": { "element": "layout" }, "target": { "element": "collapse" } },
                { "id": "layout-access", "type": "Uses", "source": { "element": "layout" }, "target": { "element": "access" } }
              ]
            },
            "Codebase Structure": {
              "packages": [{ "id": "root", "name": "packages", "type": "Root Folder",
                "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "**/src/**", "Scope": "In" } ] } } }]
            }
          }
        }
        """;

    [Fact]
    public void The_packages_the_model_states_are_clean_with_the_stock_stacks()
    {
        var result = Run(Code);

        Errors(result).ShouldBeEmpty(Describe(result));
        foreach (var (element, kind) in new[]
                 {
                     ("layout-collapse", "intent.uses"), ("layout-access", "intent.uses"), ("collapse-schema", "member.type"), ("ui-adapter", "type.exists"),
                     ("field-array-config", "member.type"), ("field-array-fields", "member.type"),
                     ("resize-stick", "member.type"), ("resize-active", "member.type"), ("resize-labels", "member.type"),
                     ("upload-file", "operation.parameters"),
                     ("layout", "component.kind"), ("content", "component.kind"), ("shell", "component.kind"),
                     ("detail", "page.route"), ("detail-id", "property.route"),
                     ("code-login-title", "region.outlet"), ("code-login-subtitle", "region.outlet"),
                     ("basic-row", "type.exists"), ("edit-row", "type.exists"), ("table-basic-rows", "member.type"), ("table-edit-rows", "member.type")
                 })
        {
            result.Claims.Where(x => x.Element == element && x.Kind == kind).ShouldNotBeEmpty($"{element} {kind}\n{Describe(result)}");
            result.Claims.Where(x => x.Element == element && x.Kind == kind).ShouldAllBe(x => x.Outcome == "verified", $"{element} {kind}\n{Describe(result)}");
        }
    }

    [Theory]
    [InlineData("layouts/src/basic/widgets/index.ts", "export { default as SidebarCollapseButton } from './sidebar-collapse-button.vue';", "export { default as SidebarCollapseButton } from '../layout.vue';", "claim/intent.uses")]
    [InlineData("stores/src/modules/index.ts", "export * from './access';", "export const useAccessStore = () => ({ accessToken: '' });", "claim/intent.uses")]
    [InlineData("form/src/index.ts", "FormSchema as AcmeFormSchema", "FormSchema as Unrelated, FormField as AcmeFormSchema", "claim/member.type")]
    [InlineData("form/src/components/resize.vue", "stickSize: { type: Number", "stickSize: { type: String", "claim/member.type")]
    [InlineData("form/src/upload.ts", "({ file }: UploadFileParams)", "({ file }: FormField)", "claim/operation.parameters")]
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
    public void The_opt_in_rules_ask_for_nothing_the_model_states_or_can_not()
    {
        var code = new Dictionary<string, string>(Code)
        {
            ["stores/src/modules/types.ts"] = """
                export interface AccessState {
                  accessToken: null | string;
                }
                """,
            ["stores/src/modules/access.ts"] = """
                import { defineStore } from 'pinia';

                import type { AccessState } from './types';

                export const useAccessStore = defineStore('core-access', {
                  state: (): AccessState => ({ accessToken: null }),
                });
                """,
            ["layouts/src/authentication/types.ts"] = """
                export interface AuthPageLayoutProps {
                  appName?: string;
                }
                """,
            ["layouts/src/authentication/authentication.vue"] = """
                <script setup lang="ts">
                import type { AuthPageLayoutProps } from './types';

                defineProps<AuthPageLayoutProps>();
                defineEmits(['update:appName']);
                </script>

                <template>
                  <RouterView />
                </template>
                """,
            ["layouts/src/basic/widgets/sidebar-collapse-button.vue"] = """
                <script setup lang="ts">
                import type { AcmeFormSchema } from '@acme/form';

                defineProps<{ schema: AcmeFormSchema; modelValue: boolean }>();
                defineEmits(['update:modelValue']);
                </script>

                <template>
                  <button>collapse</button>
                </template>
                """
        };
        var model = Model
            .Replace("""{ "id": "collapse-schema", "type": "Property", "name": "schema", "typeRef": { "element": "form-schema" } }""",
                """{ "id": "collapse-schema", "type": "Property", "name": "schema", "typeRef": { "element": "form-schema" } }, { "id": "collapse-model", "type": "Property", "name": "modelValue", "typeRef": { "type": "bool" }, "stereotypes": { "Bindable": {} } }""")
            .Replace("""{ "id": "shell", "type": "Layout", "name": "shell" },""",
                """{ "id": "shell", "type": "Layout", "name": "shell" }, { "id": "auth-folder", "type": "Folder", "name": "authentication", "children": [ { "id": "authentication", "type": "Layout", "name": "authentication" } ] },""")
            .Replace("""{ "id": "access", "type": "Store", "name": "access" }""",
                """{ "id": "access", "type": "Store", "name": "access", "children": [ { "id": "access-token", "type": "Property", "name": "accessToken", "typeRef": { "type": "string", "nullable": true } } ] }""")
            .Replace("""{ "Glob": "**/src/**", "Scope": "In" } ] } } }]""",
                """{ "Glob": "**/src/**", "Scope": "In" } ] } }, "elements": [ { "id": "must-be-modelled", "type": "Must Be Modelled", "name": "Must Be Modelled", "stereotypes": { "Must Be Modelled": { "What": ["Files", "Types", "Members"] } } } ] }]""");
        model.ShouldContain("collapse-model");
        model.ShouldContain("\"authentication\"");
        model.ShouldContain("access-token");
        model.ShouldContain("Must Be Modelled");

        var result = Run(code, model);

        // Barrels, props and state types, a Layout's props (a Layout holds no Properties) and v-model's update emits are no
        // finding.
        result.Findings.Where(x => x.Rule.StartsWith("optin/", StringComparison.Ordinal)).ShouldBeEmpty(Describe(result));

        // A type beside a props type that no component states through its props is still asked for, and so is its file.
        code["layouts/src/authentication/types.ts"] += "\nexport interface Unused {\n  a: string;\n}\n";
        var planted = Run(code, model);
        planted.Findings.Where(x => x.Rule.StartsWith("optin/", StringComparison.Ordinal)).Select(x => $"{x.Rule} {x.Subject.File}")
            .ShouldBe(["optin/unmodelled.file layouts/src/authentication/types.ts", "optin/unmodelled.type layouts/src/authentication/types.ts"], Describe(planted));
    }

    // ------------------------------------------------------------------ harness

    private static List<Finding> Errors(RunResult result) =>
        result.Findings.Where(x => x.Severity is "error" or "warning").ToList();

    private static string Describe(RunResult result) =>
        "\nClaims:\n" + string.Join("\n", result.Claims.Where(x => x.Outcome != "verified").Select(x => $"  {x.Kind} {x.Element} expected={x.Expected} -> {x.Outcome} {x.Reason} {x.Reading?.Value} {x.Reading?.At?.File}:{x.Reading?.At?.Line} {x.Reading?.Detail}"))
        + "\nFindings:\n" + string.Join("\n", result.Findings.Select(x => $"  {x.Rule} [{x.Severity}] {x.Subject.File}:{x.Subject.Line} {x.Subject.Element} {x.Message}"));

    internal static RunResult Run(IReadOnlyDictionary<string, string> code, string? model = null)
    {
        var root = Directory.CreateTempSubdirectory("driftengine-workspace-").FullName;
        try
        {
            foreach (var (path, source) in code)
            {
                var full = Path.Combine(root, path);
                Directory.CreateDirectory(Path.GetDirectoryName(full)!);
                File.WriteAllText(full, source);
            }

            var designers = FixtureModel.Build(JsonNode.Parse(model ?? Model)!, out var references);
            var packs = new[] { "intent.core", "intent.ui" }.Select(x => Pack.Stock(x)!).ToList();
            return DriftEngine.Run(new DriftInput(designers, root, packs, StockExtensions.All) { References = references });
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
