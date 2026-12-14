# CONTEXT — Intent.Blazor.FluentValidation

The durable _why_ behind this module's design. Read before modifying it.

## Purpose

Generates FluentValidation validators for the client-side data shapes a Blazor application models in the User Interface designer, and the validator provider that resolves them.

## Invariant: every Contract gets a validator, including nested ones (2026-11-26)

`ModelDefinitionValidatorTemplate` is registered for **every** Contract in the User Interface designer. That is deliberately wider than `Intent.Blazor`'s own `ModelDefinitionTemplate`, which skips a Contract nested in a Page, Dialog or Component because it emits that Contract as a nested class in the screen's code-behind instead. The validator still resolves the nested type — `MudBlazor.ExampleApp`'s `ModelInComponentValidator : AbstractValidator<ModelDefinitionInComponent.ModelInComponent>` is a test case for exactly this, and five of that app's seven Contract validators are for nested Contracts.

**Do not align this filter with `Intent.Blazor`'s.** It was briefly narrowed to match during the Modelers.UI 2.0 port, on the reasoning that a nested Contract's type could not be resolved; checking the test application disproved that before release. Narrowing it would silently stop generating validators for every form model declared inside a screen.

The template keeps its 1.x name, `ModelDefinitionValidator`, although the element it is generated for is now a Contract. Modelers.UI 2.0 renamed Model Definition to Contract but kept its element type id, so renaming the template would only change its id and output location for no gain.

## Gotcha: the Module Builder application must have Modelers.UI 2.0 installed

The template's Model Type is stored by element type id (`Contract`, formerly Model Definition). Module Builder writes the C# model type name from whichever Modelers.UI is installed in **this module's own application**, so with Modelers.UI 1.x installed there it keeps generating `ModelDefinitionModel` even though the module references 2.0 — and the build fails. Upgrading the application's Modelers.UI is what moved the registration to `ContractModel`.

The template class declaration is `Signature = Mode.Ignore`, so its base type (`CSharpTemplateBase<ContractModel>`) is hand-owned and was changed by hand; the Software Factory only rewrote the constructor.
