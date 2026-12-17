### Version 4.4.0

- Improvement: Updated NuGet package versions:
  - `Microsoft.Extensions.Hosting` 11.0.0 → 11.0.1 (net11.0, net10.0); 10.0.15 → 10.0.16 (net9.0, net8.0); 10.0.15 → 11.0.1 (net7.0, net6.0)

> ⚠️ **BREAKING CHANGES**
>
> On .NET 6 and .NET 7, Microsoft.Extensions.Hosting 11 makes `IHost.RunAsync` and `StopAsync` throw when a `BackgroundService` fails, so an application whose background service faults now exits with an error instead of 0. For details see [the breaking change](https://learn.microsoft.com/en-us/dotnet/core/compatibility/extensions/11/ihost-runasync-stopasync-throw-backgroundservice-failure).

### Version 4.3.0

- Improvement: Now built against `Intent.Modelers.CodebaseStructure` 1.4.0, which renamed the _Allows Custom File Classification_ trait to _Allows File Classification_. C# projects and solution folders in the Visual Studio designer keep supporting file classifications under the new name.

> ⚠️ **Requires Intent Architect 5.4.0-beta.6 or later.** `Intent.Modelers.CodebaseStructure` 1.4.0 needs that version, so this module's minimum client version was raised from 5.1.0 to match.

### Version 4.2.0

- Improvement: Updated NuGet package versions:
  - `Microsoft.Extensions.Hosting` 10.0.9 → 11.0.0 (net10.0); 10.0.9 → 10.0.15 (net9.0, net8.0, netstandard2.1)
- Improvement: Added `.NET 11` to the `Target Framework` property and C# `15.0` to the `Language Version` property in the Visual Studio designer.
- Improvement: A `.NET 11` project with `Language Version` set to `default` now gets C# 15.
- Fixed: In a solution whose projects target different .NET versions, NuGet package versions were raised to the highest version requested by any project, so a .NET 10 project could get a package built only for .NET 11. Versions are now only aligned between projects with the same target frameworks. This also applies to the _Consolidate Package Versions_ setting and the multiple-versions warning.

> ⚠️ **BREAKING CHANGES**
>
> This module update may change behaviour or cause compilation breaks in custom code you have written that relies on Microsoft.Extensions.Hosting v11, where a failing BackgroundService now makes IHost.RunAsync and StopAsync throw. For details see the [Microsoft.Extensions.Hosting 11 breaking change](https://github.com/dotnet/docs/blob/main/docs/core/compatibility/extensions/11/ihost-runasync-stopasync-throw-backgroundservice-failure.md).

### Version 4.1.12

- New Feature: Added _Generate Program File_ to the _.NET Settings_ stereotype, shown for Worker (`Microsoft.NET.Sdk.Worker`) projects. Turning it off leaves an existing `Program.cs` and its `.csproj` item exactly as they are and creates none, startup code other modules add to it is not applied, and no packages, framework references or project references are added on its account, including those other modules attach for that startup code (e.g. `Microsoft.Extensions.Hosting.WindowsServices`). Existing Worker projects are treated as on, so they keep generating `Program.cs`.
- Fixed: Comments in a `.csproj` were moved away from the `PackageReference` or `Using` they described, or deleted, when Intent sorted those items. The `ItemGroup` holding `Using` items also lost attributes such as `Condition` and `Label`. Comments now stay with their item, including when several packages are installed at once, attributes are kept, and an already-sorted group is left untouched. Removing a package keeps the comment above it.

### Version 4.1.11

- Fixed: An existing `launchSettings.json` is no longer rewritten on every Software Factory run (which dropped `$schema`, reordered properties, stripped the trailing newline, overwrote custom `launchUrl` values, and could crash on an unrecognized `commandName` or a missing `profiles` section) - it is now only added to, and left untouched when nothing is missing.
- Fixed: With _Materialize Folder_ on, merging into an existing `.slnx` whose entries were written by `dotnet sln add` (`src/X/X.csproj`) crashed the Software Factory with a duplicate project name. Paths are now compared after normalisation, and new entries are written without a `./` prefix.
- New Feature: Added `MSTest.Sdk` to the _.NET Settings_ _SDK_ options, with an optional _MSTest SDK Version_. An existing `Sdk` attribute that the model can't represent (e.g. `Microsoft.Build.NoTargets/3.7.0`) is no longer overwritten.
- Fixed: Platform-specific or conditional target frameworks (e.g. a .NET MAUI project's `net10.0-android;net10.0-ios`) were collapsed to the modelled framework. They are now left untouched, as is a reordered but otherwise equal `TargetFrameworks` list.
- Improvement: _Generate AppSettings File_ and _Generate LaunchSettings File_ now apply to Web, Worker and Blazor WebAssembly projects. Existing ones are migrated to on, so they keep generating both files. Turning one off leaves an existing file and its `.csproj` items exactly as they are, and drops what other modules request for it.
- Fixed: When a generated file stopped requesting its `.csproj` item settings, only its re-include item was removed, leaving its `Remove` item and an empty `ItemGroup` behind. This excluded the file from the project (e.g. `appsettings.json` was no longer copied to the output). Both items are now removed, restoring the SDK's default.
- Fixed: An existing `appsettings.json` was re-indented on every run, using `.editorconfig` settings meant for other file types. It is now left untouched when nothing is added, keeps its own formatting and comments when something is, and `.editorconfig` sections are honoured for new files.
- Fixed: A Worker project's existing `Program.cs` was overwritten, or failed to merge, and its logging settings were added to every project's `appsettings.json`. `Program.cs` is now generated in Merge mode, keeping an existing builder declaration and `Run`/`RunAsync` call. A shape it can't merge into is left untouched, and the logging settings go to that project's own `appsettings.json` only.

### Version 4.1.10

- Fixed: Regenerating an `.slnx` file discarded any `Configurations` (custom solution configurations/platforms, e.g. `Release-Linux`), per-project `BuildType` rules, a `Project`'s `Type`/`DisplayName` attributes, `BuildDependency`, `Properties`, and comments that Visual Studio or a user had added directly to the file - even when nothing about the affected project or folder actually changed. `Configurations` and each `Project` element are now preserved exactly as written, and this content survives untouched unless a structural change (a rename, move, or removal) genuinely requires touching it. Note: an `Id` attribute already present in an existing `.slnx` file is now preserved rather than stripped, since it is real content the merge never assigned - this is an intentional behaviour change.
- New Feature: Added a `Central Package Floating Versions Enabled` property to the `Visual Studio Solution Options` stereotype. When enabled, `Directory.Packages.props` gains `CentralPackageFloatingVersionsEnabled` set to `true`, which is NuGet's opt-in for floating `PackageVersion` entries (e.g. `8.0.*`) under Central Package Management - without it, NuGet fails restore with `NU1011`.

### Version 4.1.9

- Improvement: `C# Project (.NET)` and `Solution Folders` can now have the `Custom File Classification` stereotype applied to them.

### Version 4.1.8

- Fixed: Root Folder's `Relative Location` is now applied to template content outside of the Visual Studio solution as well.
- Fixed: Relocated the `Root Folder Options` stereotype to the `Codebase Structure` designer so as to control the root folder options for generated content.
- Fixed: `AddFrameworkDependency`, `AddDependency`, `AddReference`, `AddImplicitUsing`, and similar `Metadata`-backed methods silently lost their write when called from a template constructor, since `InitializeVSMetadata` reset those collections afterward. The reset now runs earlier (`BeforeTemplateRegistrations`), so these methods are safe to call from a constructor.

### Version 4.1.7

- New Feature: Added a `Root Folder Options` stereotype with a `Relative Location` property, letting an application's output root be shifted uniformly so the `.sln`/`.slnx`, `.gitignore`, and centrally-managed `Directory.Packages.props` can be generated in a shared container folder distinct from the application's own output location.
- Fixed: Setting `Solution Relative Location` moved the `.sln`/`.slnx` file without updating the project reference paths inside it, producing invalid, unresolvable project references.
- Improvement: Upgraded to better leverage the newer `EmitOrPublish` API so as to be able support advanced Codebase Structure scenarios.
- Fixed: The `Output Type` property of the `.NET Settings` stereotype was hidden and unsettable when `SDK` was set to `Aspire.AppHost.Sdk`, and the Software Factory would fail to run against any application with such a project with a "Failed to load property "Output Type" for stereotype [.NET Settings]" error. `Output Type` can now be set regardless of the selected `SDK`.
- Fixed: An existing `launchSettings.json` containing a `Container (.NET SDK)` profile (`commandName` of `SdkContainer`, added by `dotnet publish`/Visual Studio container tooling) failed to parse, crashing the Software Factory for the affected project. `SdkContainer` is now a recognized `commandName` value.

### Version 4.1.6

- Fixed: Switching a solution's format from classic `.sln` to `.slnx` crashed the Software Factory on the first run after the switch. Since both templates share the same output Id, the old `.sln` file's content was still being handed to the `.slnx` merger as its file/merge history; that content isn't XML at all, so it failed to parse and the run crashed. A format switch is now detected and treated as a fresh generation instead.

### Version 4.1.5

- Fixed: Renaming a project, moving it to a different Solution Folder, or renaming its Solution Folder could duplicate the project across two folders in `.slnx`, breaking all further generation.
- Improvement: Unparsable `.slnx` files now raise a clear, actionable error (with the file's content) instead of an opaque exception.
- Fixed: `.slnx` merging could incorrectly run against a classic `.sln` file's output and fail, since both templates share the same template Id.

### Version 4.1.4

- Improvement: Items manually added to `<NoWarn>` in the csproj will now be merged with items modelled in Intent Architect.
- Improvement: .NET C# Projects with their SDK set to `Microsoft.NET.Sdk.Worker` will now have `Program.cs` files generated for them.

### Version 4.1.3

- Improvement: Comments in the appsettings are preserved when running the Software Factory.
- Improvement: Added support for the `.slnx` (XML Solution) solution format. Apply the `Visual Studio Solution Options` stereotype to a solution and set `Solution File Format` to `XML Solution (.slnx)` to generate an `.slnx` file instead of the classic `.sln`. Switching format automatically removes the old file via the Software Factory's staged changes.

### Version 4.1.2

- Improvement: Migration to correct `.agent` folder location when required in certain scenarios.
- Fixed: `Console App (.NET Framework)` and `WCF Service Application` project types were generating `net48` instead of the correct `v4.8` for `<TargetFrameworkVersion>` in legacy `.csproj` files when `.NET Framework 4.8` was selected.

### Version 4.1.1

- Improvement: Moved common folder logic to `Intent.Modelers.CodebaseStructure`

### Version 4.1.0

- Fixed: Support for `Folders` and `Output Anchor`s directly off the root folder.
- Fixed: Migration to 4.0.0 will set the Package correctly to `Root Folder` specialization type.

### Version 4.0.1

- Fixed: SQL Server Database Project templates now correctly switch generated `.sqlproj` XML structure when toggling between `.NET Framework` and `SDK` project types.

### Version 4.0.0

- The Visual Studio Designer has been removed and its functionality has been moved into a new `Codebase Structure` designer. This designer has changed Visual Studio solutions from being modelled as packages to instead be modelled as elements within a package, allowing you to make multiple Visual Studio solutions without needing to make multiple packages.

### Version 3.9.10

- Fixed: Updated `Intent.Persistence.SDK` to latest version to resolve compatibility issues.

### Version 3.9.9

- Improvement: LaunchSettings.json LaunchURL now updates the default launch URL path for modules like Scalar / SwashBuckle.
- Fixed: Service Fabric service `ServiceManifest.xml` and `Settings.xml` files were not being placed in the correct folder structure.

### Version 3.9.8

- Improvement: It is now possible to specify "Aspire.AppHost.Sdk" as an SDK option for .NET Projects in the Visual Studio designer.
- Improvement: Service Fabric .xml files are now individual templates which can be manipulated by other templates.

### Version 3.9.7

- Improvement: Updated module documentation to use centralized documentation site.

### Version 3.9.6

- Fixed: Adding `appsettings.json` for a standard C# Class project will make sure that it will output to target output folder during compilation.
- Fixed: Updated `LaunchSettings.json` parsing to take in account the scheme (http vs https) of the ApplicationUrl

### Version 3.9.5

- Fixed: Standard C# Projects did not receive app settings supplied in general.

### Version 3.9.4

- Improvement: The NuGet installer now respects `IntentIgnore="true"` on `<PackageReference />` elements in `.csproj` files.

### Version 3.9.3

- Improvement: Added `BaseUrl` stereotype to the relevent project, so that other applications creating proxies can read the URL value.

### Version 3.9.2

- Fixed: Solution `sln` files didn't sync at all when one project didn't have all the right properties defined.

### Version 3.9.1

- Improvement: `Roles` can now disable the creation of sub-folders by `Template Outputs` on installation.

### Version 3.9.0

- Feature: It is now possible to model dependencies between projects in the Visual Studio designer, allowing for templates to be able to handle more complex solution structures, such as multiple entry assemblies.
- Feature: Template outputs now allow filtering and controlling whether they're enabled.
- Improvement: Opt-in to add `appsettings.json` and `launchSettings.json` to a standard `Microsoft.NET.Sdk` project type.
- Fixed: `Folder Options` for `Solution Folders` can now materialize for files in general, not just `csproj` files.
- Fixed: Detect when cyclic dependencies exist between projects due to template dependencies and show useful error message rather than the Software Factory crashing without showing any error at all.

> ⚠️ NOTE
> 
> Specifying `RelativeOutputPathPrefix` will only work if none of the `Solution Folders` have materialized folders switched on.

### Version 3.8.15

- Improvement: Added option for `.NET 10` to the `Target Framework` property on the `.NET Settings` stereotype in the Visual Studio designer.
- Fixed: Removed obsolete dependency `Intent.Application.DependencyInjection.AutoMapper` from the module.

### Version 3.8.14

- Fixed: Fixed Solution Relative Location path using `Path.GetFullPath` to correctly handle relative locations like ../.
- Improvement: Updated `.gitignore` to exclude Intent Architect `*.application.log` files.
- Improvement: Added support for variable syntax in package versions..

### Version 3.8.13

- Improvement: Added stereotype descriptions in preperation for Intent Architect 4.5. 

### Version 3.8.12

- Improvement: Ability to override the name and location of the Visual Studio solution file name, through the `Visual Studio Solution Options` stereotype.
- Improvement: Ability to have Solution folder Materialized as actual folder in through the `Folder Options` stereotype.

### Version 3.8.11

- Improvement: Added `.NET Framework 4.8.1` and added ability to set `.NET Framework` version on `SQL Database Projects`.

### Version 3.8.10

- Improvement: The output location of the `Directory.Packages.props` file can now be configured.

### Version 3.8.9

- Improvement: It is now possible to specify whether a `.csproj` item type was implicitly added, allowing item types to have an `Include` action without a `Remove` action having to also be generated.

### Version 3.8.8

- Improvement: It is no longer possible to create `Template Output` elements (these are always installed as needed by modules).

### Version 3.8.7

- Improvement: Added help topics for the Visual Studio Designer.
- Improvement: Additional readme help topics added.
- Fixed: `PackageVersions` located in projects that are imported from the `Directory.Packages.props` are now taken into account when the props file is being generated.

### Version 3.8.6

- Fixed: Fixed Software Factory error when an application is using the `ASP.NET Core Web Application` project type.

### Version 3.8.5

- Improvement: Under C# Project Options, Language Version now has an additional option `13.0`.
- Fixed: A Software Factory exception would occur when a `Directory.Packages.props` wasn't in the same folder as the solution folder (e.g. it was in a parent folder).

### Version 3.8.4

- Improvement: Environment variables values changed in `launchsettings.json` will no longer be overwritten when running the Software Factory
- Improvement: NuGet packages with `PrivateAssets` property set are not automatically trimmed from the project file.

### Version 3.8.3

- Improvement: LocalSettings json file to allow `FUNCTIONS_WORKER_RUNTIME` to be set dynamically for upcoming Azure Functions Isolated processes.
- Fixed: Changed `.gitIgnore` file to `.gitignore`.

### Version 3.8.2

- Fixed: `appsettings.json` files would not respect formatting settings from `.editorconfig` files being generated/updated by the Software Factory.
- Improvement: Added support for .gitignore files. Existing applications upgrading to version 3.8.2 will have the setting set to `false` by default, while new applications will have the setting set to `true` by default. If the setting value is `true`, the file will be generated if it does not exist, and an existing .gitignore file will not be changed.

### Version 3.8.1

- Feature: It is now possible to model custom implicit usings for a project in the Visual Studio designer. Right-click a project and select the `Add Custom Implicit Usings` option, then right-click on that and add as many `Implicit Using`s as desired.
- Improvement: Added support for external project references on CSharpProject.
- Improvement: `.csproj` templates for .NET Core / 5+ Projects now implement `ICanContainGlobalUsings`.

### Version 3.8.0

- Improvement: 4.3 upgrade

### Version 3.7.8

- Improvement: Added support for modeled Implicit NuGet package dependencies.

### Version 3.7.7

- Improvement: When generating CSProj file, the template now not install direct NuGet package dependencies if there is a transitive dependency on the package through a dependent CSProj file.

### Version 3.7.6

- Improvement: Updated module NuGet packages infrastructure.

### Version 3.7.5

- Fixed: A `Could not load file or assembly 'NuGet.Versioning...` exception would occur when using this module with Intent Architect version 4.3.0-beta.4 or higher.

### Version 3.7.4

- Improvement: Added `launchSettings.json` for `Microsoft.NET.Sdk.Worker` projects.

### Version 3.7.3

- Improvement: Added support for appsettings.json respecting `.editorconfig` files.

### Version 3.7.2

- Improvement: Support added for `AddUserSecretsEvent` and `AddProjectPropertyEvent`.

### Version 3.7.1

- Fixed: Nuget version consolidation would break under certain circumstances.

### Version 3.7.0

- Improvement: Aligned VS Solution Project Type Ids to the new project system ids (https://github.com/dotnet/project-system/blob/main/docs/opening-with-new-project-system.md).
- Improvement: Updated generated VS `Sln` file versioning Info

### Version 3.6.2

- Improvement: `appsettings.json` added for `CSProject` using the `Microsoft.NET.Sdk.Worker` SDK e.g. Windows Services.
- Improvement: Added the `Microsoft.AspNetCore`  logging level to be `Warning` in-line with VS Templates for Asp.Net projects.
- Fixed: Modified default logging behavior from Warning to Information to align with Serilog's default behavior.
 
### Version 3.6.1

- Improvement: Modernized the Visual Studio icon to the 2022 version.

### Version 3.6.0

- Feature: Added support for [JavaScript Projects](https://learn.microsoft.com/visualstudio/javascript/javascript-project-system-msbuild-reference).
- Improvement: Deprecated ".NET Core" project types are no longer visible on the context menu, use `C# Project (.NET)` instead and change the `SDK` and other options on it to create equivalent projects.
- Improvement: Options to create ".NET Framework" projects are now hidden by default, to have these options show use toggle the `Enable .NET Framework project creation` application setting.
- Improvement: `Add .NET Core Version` and `Add .NET Framework Version` options are now hidden unless you have the `Intent.ModuleBuilder` module installed.
- Improvement: Solution Folders will now be generated in `.sln` files for templates with a relative output location when their output is in the package root or a Solution Folder.
- Fixed: NuGet package removals weren't being processed.
- Fixed: Certain `.sln` files could cause exceptions to be thrown during Software Factory execution.

### Version 3.5.1

- Fixed: Fix an issue where `Root Namespace` project setting was not working.

### Version 3.5.0

- New Feature: It is now possible to specify `Use minimal hosting model` and `Use top-level statements` on `.NET Project`s with their `SDK` set to `Microsoft.NET.Sdk.Web`.
- New Feature: Added support for working with program and startup files with combination of "use minimal host model" and "use top-level-statements".
- Improvement: Final .NET 8 support.
- Improvement: Sending multiple `AppSettingRegistrationRequest` and `ConnectionStringRegistrationRequest` requests will only log a warning if the key and values are **not** the same.
- Fixed: Environment Variables, originating from other modules, targeting specific Launch Setting Profiles will now populate correctly in the launchsettings.json
- Fixed: Validation checks added to ensure no duplicate Template Outputs and no duplicate Folder names exist within the same folder. Error message takes you straight to the Visual Studio designer where the violation occurs.

### Version 3.4.2

- Fixed: Target Framework for `.NET 8` will output correct version number in `csproj` file. 

### Version 3.4.1

- Improvement: Removed `Could not determine framework element for project "<project path>". If you're using a "Directory.Build.props" file, change the project's Target Framework to "(unspecified)"` warning.
- Improvement: Added `WSL2` as a CommandName option for `launchsettings.json`.
- Fixed: `launchSettings.json` was incorrectly generated as `launchsettings.json` which would cause issues on case-sensitive file systems (thank you to [@shainegordon](https://github.com/shainegordon) for their [PR](https://github.com/IntentArchitect/Intent.Modules.NET/pull/5) for this).

### Version 3.4.0

- New Feature: It is now possible to enable [Central Package Management (CPM)](https://learn.microsoft.com/nuget/consume-packages/central-package-management) for a Solution in the Visual Studio designer. Refer to the [README](https://github.com/IntentArchitect/Intent.Modules.NET/blob/development/Modules/Intent.Modules.VisualStudio.Projects/README.md#central-package-management) for more information.

### Version 3.3.32

- Fixed: Folder Options no longer targets `Folder`s from `Intent.Common.Types` which causes conflicts with the `Folder` type in the Visual Studio module.

### Version 3.3.30

- Improvement : Added Blazor WebAssembly configuration options for `launchsettings.json`.

### Version 3.3.30

- Improvement: `launchsettings.json` now listens for an event named `LaunchProfileHttpPortRequired` and if received will add a regular `http://...` entry to a profile's `applicationUrl` when it only contains a single `https://...` item.

### Version 3.3.29

- Improvement: Added the following as available SDK options for .NET Projects making the list [complete](https://learn.microsoft.com/dotnet/core/project-sdk/overview#available-sdks):
  - `Microsoft.NET.Sdk.Razor`
  - `Microsoft.NET.Sdk.Worker`
  - `Microsoft.NET.Sdk.WindowsDesktop`
- Added" Support for `RemoveNugetPackageEvent` event to un-install removed / redundant Nuget packages.

### Version 3.3.28

- Improvement: Added `Microsoft.NET.Sdk.BlazorWebAssembly` as an available SDK option for .NET Projects.

### Version 3.3.27

- Improvement: Added `10.0`, `11.0` and `12.0` as selectable C# Project `Language Version`s.
- Improvement: Added `.NET 8.0` as a selectable `.NET Version` option.
- The template for `local.settings.json` for Azure Functions projects will now automatically flatten hierarchical settings from `AppSettingRegistrationRequest`s into a discrete key per field with `:` used to represent its hierarchical location which .NET's configuration system is able to reassemble into a hierarchical object at runtime.

### Version 3.3.26

- Fixed : Software Factory would throw "Duplicate Key" exception if a NuGet package, for the same package, existed more than once. If now works with the first one it finds.
- Improvement: Manage Dependency Versions for nuget packages found in C# projects used to create Intent Architect Modules.
- Improvement: Newly generated `launchsettings.json` profile for API profiles will no longer have HTTP urls since there are just too many instances where the startup application breaks due to conflicting ports being detected. Sticking to HTTPS alleviates that. Also its best practice to design your APIs for HTTPS.

### Version 3.3.25

- Improvement: Updated dependencies and supported client versions to prevent warnings when used with Intent Architect 4.x.

### Version 3.3.24
- Update : Adjusting `launchSettings.json` to start as Https, made `isSSL` setting more inline with `VS` behaviour.

### Version 3.3.22

- Fixed: Updates to `.csproj` files would not always be applied.

### Version 3.3.21

- Improvement: Added support for Implicit Usings for projects.
- Fixed: Added SSL URI in `applicationUrl` for `Project` Laumch Profiles.

### Version 3.3.19

- Fixed: Exceptions would get thrown when certain aspects of a `.csproj` file were declared in or used properties defined in a `Directory.Build.props` file:
    - When `<TargetFramework(s) />` is not defined in the `.csproj` file, a warning will now occur with advice to use the `(unspecified)` option in the Visual Studio designer.
    - When a `<PackageReference />`'s `Version` is unparseable as a semantic version (for example due to being an MSBuild variable), it is now ignored.

### Version 3.3.18

- Improvement: Added .NET 7.0 version option.
- Improvement: Added support for generating `Remove` element types for file items in .NET `.csproj` files.
- Improvement: The `Root Namespace` value of a project in the Visual Studio designer is now made available on `IOutputTarget.Metadata` under the `Root Namespace` key.

### Version 3.3.17

- Improvement: Updated description of module.

### Version 3.3.16

 - Fixed: Nullable types not being indicated when `Nullable` is set to `enable`.

### Version 3.3.15

- Improvement: Updated `Nullable` stereotype property for the `C# Project Options` stereotype to have all available options for `.csproj` files.

### Version 3.3.14

- Improvement: If a `.csproj` file has a defined value when its corresponding property in the `.NET Core Settings` stereotype is blank, it will no longer be removed from the `.csproj` file.
- `IntentIgnore="true"` can now be applied to file item sub-elements in `.csproj` files.
- Fixed: `No project found for id "{projectId}"` exception would be thrown when a `Template Output` was in a solution folder and not a project.

### Version 3.3.13

- Fixed: local.settings.json doesn't support object values and better measures have been applied. 

### Version 3.3.12

- Fixed: Folder Options stereotype not applicable to normal folders in other designers.
- Fixed: An exception would occur when running the software factory after renaming a project in the Visual Studio designer.
- Fixed: When `WithBuildAction("None")` was specified for a template targetting an `.sqlproj` file, instead of it having an `ItemType` of `None`, it would exclude it completely.
- Fixed: An exception would occur in `LocalSettingsJsonTemplate` when an `AppSettingRegistrationRequest` had an anonymous object for its `Value`.
