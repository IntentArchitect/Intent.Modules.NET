# project.exists

The Codebase Structure's C# Projects against the project files the code has (user decisions, 2026-12-04). Each C# Project claims its project file exists (`project.exists`), named for the element as Visual Studio names it, anywhere under the output folder: that a file exists isn't reading its code, so a test project the Drift Scope leaves out is still there. A project file in scope that no C# Project is named for, such as a project added by hand, is `csharp/unmodelled.project`. Neither applies where the Codebase Structure models no C# projects. What a project file says isn't checked: the Software Factory writes it from the model.

## verified

Ordering's Domain and its tests are mirrored as C# Projects. The test project is Out of the Drift Scope, and its project file is still found.

```json case
{ "phase": 2, "kinds": ["project.exists"], "requirements": ["R2", "R28"], "packs": ["intent.core", "intent.projects"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Ordering", "type": "Root Folder",
        "stereotypes": {
          "Drift Scope": { "Entries": [
            { "Glob": "src/**", "Scope": "In" },
            { "Glob": "tests/**", "Scope": "Out", "Reason": "Tests, not the design" }
          ] }
        },
        "elements": [
          { "id": "solution", "type": "Visual Studio Solution", "name": "eShop",
            "children": [
              { "id": "domain-project", "type": "C# Project (.NET)", "name": "Ordering.Domain" },
              { "id": "tests-project", "type": "C# Project (.NET)", "name": "Ordering.UnitTests" }
            ] }
        ] }]
    }
  }
}
```

```xml file src/Ordering.Domain/Ordering.Domain.csproj
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
  </PropertyGroup>
</Project>
```

```csharp file src/Ordering.Domain/Order.cs
namespace eShop.Ordering.Domain;

public class Order
{
}
```

```xml file tests/Ordering.UnitTests/Ordering.UnitTests.csproj
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
  </PropertyGroup>
</Project>
```

```json expect
{
  "claims": [
    { "kind": "project.exists", "element": "domain-project", "outcome": "verified", "at": "src/Ordering.Domain/Ordering.Domain.csproj:1" },
    { "kind": "project.exists", "element": "tests-project", "outcome": "verified", "at": "tests/Ordering.UnitTests/Ordering.UnitTests.csproj:1" }
  ],
  "findings": [
    { "rule": "claim/project.exists", "count": 0 },
    { "rule": "csharp/unmodelled.project", "count": 0 }
  ]
}
```

## settings-written-from-the-model

A C# Project's own settings and references, as Intent.VisualStudio.Projects models them, aren't asked about: the Software Factory writes the project file from them.

```json case
{ "phase": 2, "base": "verified", "kinds": ["project.exists"], "requirements": ["R32"], "packs": ["intent.core", "intent.projects"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Ordering", "type": "Root Folder",
        "stereotypes": {
          "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] }
        },
        "elements": [
          { "id": "solution", "type": "Visual Studio Solution", "name": "eShop",
            "children": [
              { "id": "domain-project", "type": "C# Project (.NET)", "name": "Ordering.Domain",
                "stereotypes": {
                  ".NET Settings": { "SDK": "Microsoft.NET.Sdk", "Root Namespace": "eShop.Ordering.Domain" },
                  "C# Project Options": { "Nullable": "enable" }
                } },
              { "id": "api-project", "type": "C# Project (.NET)", "name": "Ordering.API",
                "stereotypes": { "Launch Settings": { "Launch Browser": "true" } } }
            ] }
        ] }],
      "associations": [
        { "id": "api-references-domain", "type": "Project Reference", "source": { "element": "api-project" }, "target": { "element": "domain-project" } }
      ]
    }
  }
}
```

```xml file src/Ordering.API/Ordering.API.csproj
<Project Sdk="Microsoft.NET.Sdk.Web">
  <ItemGroup>
    <ProjectReference Include="..\Ordering.Domain\Ordering.Domain.csproj" />
  </ItemGroup>
</Project>
```

```json expect
{
  "claims": [
    { "kind": "project.exists", "element": "domain-project", "outcome": "verified" },
    { "kind": "project.exists", "element": "api-project", "outcome": "verified" }
  ],
  "findings": [
    { "rule": "engine/noVocabulary", "count": 0 },
    { "rule": "csharp/unmodelled.project", "count": 0 }
  ]
}
```

## missing

The Codebase Structure models an Ordering.Payments project the code doesn't have: drift.

```json case
{ "phase": 2, "base": "verified", "kinds": ["project.exists"], "requirements": ["R1", "R8"], "packs": ["intent.core", "intent.projects"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Ordering", "type": "Root Folder",
        "stereotypes": {
          "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] }
        },
        "elements": [
          { "id": "solution", "type": "Visual Studio Solution", "name": "eShop",
            "children": [
              { "id": "domain-project", "type": "C# Project (.NET)", "name": "Ordering.Domain" },
              { "id": "payments-project", "type": "C# Project (.NET)", "name": "Ordering.Payments" }
            ] }
        ] }]
    }
  }
}
```

```json expect
{
  "claims": [
    { "kind": "project.exists", "element": "domain-project", "outcome": "verified" },
    { "kind": "project.exists", "element": "payments-project", "outcome": "contradicted", "expected": "present" }
  ],
  "findings": [
    { "rule": "claim/project.exists", "severity": "error", "subject": "payments-project" }
  ]
}
```

## located-beside-the-output-folder

The mirrored solution has a project beside the application's own code: `Shared.Kernel`'s Relative Location is `../Shared.Kernel`. The walk takes in every project's folder wherever it sits, so its project file is found there, and the Drift Scope row on the project reads its code: `Money` is verified, its path relative to the output folder. An adopted solution's mirrored project in a sibling folder was reported as not in the code.

```json case
{ "phase": 2, "kinds": ["project.exists", "type.exists"], "requirements": ["R2", "R28"], "packs": ["intent.core", "intent.projects", "intent.domain"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Shop.Domain",
        "elements": [
          { "id": "money", "type": "Class", "name": "Money" }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Ordering", "type": "Root Folder",
        "stereotypes": {
          "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] }
        },
        "elements": [
          { "id": "solution", "type": "Visual Studio Solution", "name": "eShop",
            "children": [
              { "id": "domain-project", "type": "C# Project (.NET)", "name": "Ordering.Domain" },
              { "id": "kernel-project", "type": "C# Project (.NET)", "name": "Shared.Kernel",
                "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "**", "Scope": "In" } ] } } }
            ] }
        ] }]
    }
  },
  "folderPaths": { "solution": ".", "domain-project": "src/Ordering.Domain", "kernel-project": "../Shared.Kernel" }
}
```

```xml file src/Ordering.Domain/Ordering.Domain.csproj
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
  </PropertyGroup>
</Project>
```

```xml file ../Shared.Kernel/Shared.Kernel.csproj
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
  </PropertyGroup>
</Project>
```

```csharp file ../Shared.Kernel/Money.cs
namespace Shared.Kernel;

public class Money
{
}
```

```json expect
{
  "claims": [
    { "kind": "project.exists", "element": "domain-project", "outcome": "verified", "at": "src/Ordering.Domain/Ordering.Domain.csproj:1" },
    { "kind": "project.exists", "element": "kernel-project", "outcome": "verified", "at": "../Shared.Kernel/Shared.Kernel.csproj:1" },
    { "kind": "type.exists", "element": "money", "outcome": "verified", "at": "../Shared.Kernel/Money.cs:3" }
  ],
  "findings": [
    { "rule": "claim/project.exists", "count": 0 },
    { "rule": "csharp/unmodelled.project", "count": 0 }
  ],
  "filesRead": { "include": ["../Shared.Kernel/Money.cs"] }
}
```

## added-by-hand

A project added to the code by hand, which the Codebase Structure doesn't model: drift, on the project file.

```json case
{ "phase": 2, "base": "verified", "kinds": ["project.exists"], "requirements": ["R1", "R8"], "packs": ["intent.core", "intent.projects"], "language": "csharp" }
```

```xml file src/Ordering.Tools/Ordering.Tools.csproj
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
  </PropertyGroup>
</Project>
```

```json expect
{
  "findings": [
    { "rule": "csharp/unmodelled.project", "severity": "error", "subject": "src/Ordering.Tools/Ordering.Tools.csproj:1", "messageContains": "doesn't model" },
    { "rule": "csharp/unmodelled.project", "subject": "src/Ordering.Domain/Ordering.Domain.csproj:1", "count": 0 }
  ]
}
```

## no-projects-modelled

A Codebase Structure that models no C# projects doesn't mirror the solution, so its project files aren't asked for.

```json case
{ "phase": 2, "base": "verified", "kinds": ["project.exists"], "requirements": ["R1"], "packs": ["intent.core", "intent.projects"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Ordering", "type": "Root Folder",
        "stereotypes": {
          "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] }
        } }]
    }
  }
}
```

```json expect
{
  "findings": [
    { "rule": "csharp/unmodelled.project", "count": 0 },
    { "rule": "claim/project.exists", "count": 0 }
  ]
}
```

## ambiguous

Two project files in scope are named for Ordering.Domain, a copy beside the real one, so which is the project can't be told: can't verify, naming both.

```json case
{ "phase": 2, "base": "verified", "kinds": ["project.exists"], "requirements": ["R43"], "packs": ["intent.core", "intent.projects"], "language": "csharp" }
```

```xml file src/Legacy/Ordering.Domain/Ordering.Domain.csproj
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
  </PropertyGroup>
</Project>
```

```json expect
{
  "claims": [
    { "kind": "project.exists", "element": "domain-project", "outcome": "cantVerify", "reason": "ambiguous" }
  ],
  "findings": [
    { "rule": "claim/project.exists", "severity": "error", "subject": "domain-project", "messageContains": "src/Legacy/Ordering.Domain/Ordering.Domain.csproj" }
  ]
}
```
