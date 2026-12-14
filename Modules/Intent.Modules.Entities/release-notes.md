### Version 5.3.7

- Fixed: Entity interfaces, and the explicit interface implementations that forward to the entity, now name operation parameters the same way the entity class does. Previously they used the parameter name exactly as modelled. A parameter modelled as `Department` was `department` on the class but `Department` on the interface. A parameter named after a C# keyword (e.g. `object`) generated a forwarding call that did not compile. Parameters modelled in camelCase generate the same code as before.

### Version 5.3.6

- Fixed: `UpdateHelper` no longer generates a redundant null-forgiving operator (`!`) that SonarAnalyzer rule S8969 reports, which failed builds with warnings treated as errors.
- Improvement: The `domain-entity` skill is shorter, keeping the Intent-specific rules for filling in a modelled constructor or operation, and its description names the situation it covers.

### Version 5.3.5

- Improvement: Updated output path of some templates to not be nested in an `Entities` folder.

### Version 5.3.4

- Improvement: Added default Template Classification and Priorities.

### Version 5.3.3

- Fixed: The Domain Entity State template now falls back to the behaviour template's role when resolving a generalization parent that only registered a behaviour-role template (e.g. a stub for a referenced-package base class), and raises a clear error naming the class when neither role resolves, instead of a raw dependency-resolution exception.
- Improvement: Reworded the `domain-entity` AI skill description to an imperative "MUST load before..." trigger naming the entity file the agent is about to edit, so coding agents reliably load it instead of skipping it.

### Version 5.3.2

- Fixed: When "Separate state from behaviour" is enabled, the state template now uses a live `CSharpClass` reference (instead of a string) for parent class inheritance. This ensures `BaseType` carries metadata, allowing `GetRootEntity()` to correctly walk the inheritance hierarchy and resolve primary keys in downstream modules (e.g. EF Core Repositories).

### Version 5.3.1

- Improvement: Updated Skill Template to new extensible version.

### Version 5.3.0

- Improvement: Added 5.0 AI support.
- Improvement: Format DTO default values to valid C# code for a given type.

### Version 5.2.3

- Improvement: Improved handling of collection default values on constructors

### Version 5.2.2

- Fixed: `SynchronizeCollection`: when `changedCollection` is `null`, the `baseCollection` will iterate safely to clear out all its entries.

### Version 5.2.1

- Improvement: Adding C# Attributes on Properties of Entities are now in `Merge` mode so that you no longer need to manually override Intent annotations yourself.

### Version 5.2.0

- Improvement: Added support for importing changes from code base to designers.

### Version 5.1.16

- Improvement: Added method in `UpdateHelper` called `SynchronizeCollection` which Synchronizes a collection by adding and removing items to match the changed collection.

### Version 5.1.15

- Improvement: Updated module documentation to use centralized documentation site.

### Version 5.1.14

- Improvement: Methods with no auto-implementation will now generate with an `IntentManaged` Body mode of Merge and their `throw new NotImplemented()` statements have been commented with [IntentInitialGen to prevent them from returning when deleted](https://docs.intentarchitect.com/articles/application-development/code-management/code-management-csharp/code-management-csharp.html#the--intentinitialgen-instruction). (Note: A side effect of this improvement is that entries may appear in the Customizations tab of the Software Factory or existing entries may no longer be approved and they will need to reviewed).

### Version 5.1.13

- Improvement: Added stereotype descriptions in preperation for Intent Architect 4.5. 

### Version 5.1.12

- Improvement: Added support for `Domain` and `Services` naming conventions for `Entities`, `Attributes` and `Operations`.

### Version 5.1.11

- Improvement: `Column` stereotype applied to Data Contract Attributes will not be honoured in realized code.

### Version 5.1.10

- Improvement: When available, constructor on a parent domain entity will be invoked from a child domain entity constructor, instead of inherited properties being set explicitly.

### Version 5.1.9

- Fixed: Hierarchical Data Contracts call base constructors correctly.

### Version 5.1.8

- Improvement: Domain `entities` will now get a default constructor (if no other constructor is defined) to set the value of qualifying attributes to `null!`
- Improvement: Updated module icon

### Version 5.1.7

- Improvement: Converted `CollectionExtensions` to use Builder pattern
- Improvement: General code clean up to remove several code warnings.

### Version 5.1.6

- Improvement: Generated code more aligned with best practices
- Improvement: Domain entity collection initialization will use the simplified syntax when applicable 
- Fixed: The default type of a primitive collection is now `IList` (instead of `ICollection`), allowing it to be saved by Entity Framework

### Version 5.1.5

- Improvement: General code clean up to remove several code warnings.
- Improvement: Relaxed some implementations from `ICollection` to `IEnumerable` to make them more accessible (`CompareCollections` and `CreateOrUpdateCollection`).
- Fixed: Values on associations would not be generated on entities.

### Version 5.1.4

- Fixed: Domain Behaviours not discoverable by a specific role.

### Version 5.1.3

- Improvement: Updated module NuGet packages infrastructure.

### Version 5.1.2

- Improvement: Added `TODO` comments on `NotImplementedException`.

### Version 5.1.1

- Improvement: Updated `Entity` template metadata that the c# class represents the model, so it can be inferred by the Advanced mapping system.

### Version 5.1.0

- Improvement: `DataContractTemplate` update to include `RepresentsModel` to aid in advanced mapping detection scenarios.
- Improvement: `DataContractTemplate` constructor will accept parameters to initialize base class first before accepting parameters to populate its own attributes.
- Improvement: `DataContractTemplate` checks the base type now through its own Generalization association instead of the `Base Type` (Type References).

### Version 5.0.3

- Fixed: Data Contract does not apply Base Type when it is set in the designer.

### Version 5.0.2

- Improvement: Made small changes to UpdateHelper to make it more extensible.

### Version 4.4.2

- Improvement: Primary domain entity interface qualified properties now also have a `model` metadata populated for identification in other modules.
- Fixed: Updated explicit implementations on domain entities to use actual explicit implementation methods on CSharpFileBuilder.

### Version 4.4.0

- Improvement: Description Attributes can be applied to `Enum` literals through the usage of the Description Stereotype.
- Improvement: Added code documentation for all helper code.
- Improvement: Entity classes have the Intent Tag Mode set to `Implicit` to reduce the noise caused by the Intent Managed Attributes.

### Version 4.3.7

- Improvement: Added support for `abstract` operations, and override implementations in derived classes. 
- Fixed: Parameterless `public` constructor with `<Property> = null!` statements will no longer be generated in order to avoid impacting already existing files with unmanaged constructors.

### Version 4.3.6

- Update: Adding explicit parameterless constructors, when there are no constructors to remove nullabilty warning's on `Properties` which should be dealt with through constructor usage.

### Version 4.3.5

- Update: Automatically add `async` modifier to Async domain operations.

### Version 4.3.4

- Update: Base classes not have `protected` setters, rather than `private` setters, to make them more accessible in the inheritance hierarchy.
- Update: Generic type parameters specified for `Class`es in the Domain Designer are now respected during generation of entities.

### Version 4.3.3

- Fixed: Constructor and Operation mappings don't respect Pascal-casing of Properties when camel-casing is used in the designer.

### Version 4.3.2

- Updated code-management instructions to ignore constructor body by default.

### Version 4.3.1

- Update: Removed various compiler warnings.
- Domain entity operations will now also be detected as `async` if their name is suffixed with `Async`.
- Asynchronous domain entity operations now have an additional `CancellationToken cancellationToken = default` parameter.

### Version 4.3.0

- Default Values are now populated on Operation Parameters and Constructor Parameters.
- Update: When `Ensure Private Property Setters` is enabled, association collections are now generated as `IReadOnlyCollection`s.
- Update: Comments on `Entity`s and their members are now added as XmlDocComments to generated code. 

### Version 4.2.2

- Updated dependencies and supported client versions to prevent warnings when used with Intent Architect 4.x.

### Version 4.2.1

- Fixed unresolved namespaces for Domain types like Data Contracts.

### Version 4.2.0

- Sets default value on properties as per Domain designer

### Version 4.1.0

- Auto-implements operations that are mapped (supported in Intent.Modelers.Domain <= 3.4.0). 

### Version 4.0.5

- Enums will now generate comments captured in designers.

### Version 4.0.4

- Fixed: `UpdateHelper` would not correctly handle sources with null values.
- Fixed: Domain Entity collection property initializers would not have generic type arguments included.

### Version 4.0.3

- Fixed: When "Separate State from Behaviour" was selected, `using System;` would not be added for `NotImplementedException`s innew operations causing a compilation error.
- Updated `UpdateHelper` so that if `changedCollection` is `null`, it will only ignore the update request.

### Version 4.0.2

- Support for `[Flags]` attribute on enums. To add this attribute, apply the `Flags` stereotype to the enum.

### Version 4.0.1

- Fixed: `Intent.Modules.Entities` nuget package has incorrect dependency on `Intent.Modules.Constants`.

### Version 4.0.0

This version allows users to select their preferences for the Entities pattern from the Domain Settings (see Application Settings). 
These include the following options:

- Support for private setters - useful for ensuring a rich domain model and preventing anaemic access to properties.
- Support for separating state from behaviour - for when keeping rich domain behaviours separate from the state properties is preferred.
- Support for entity interfaces - recommended only when very strict control to the domain is necessary.

> This verion is implemented using the `CSharpFile` builder pattern for the various templates.

### Version 3.3.13

- Fixed: Entity Interface template now generates the `?` symbol when a nullable Enum is specified on the operation.
