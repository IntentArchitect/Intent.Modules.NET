### Version 1.0.0

- New Feature: Banned API, Dependency Restriction, New Packages and Protected Files rule types for the drift engine, placed on Codebase Structure folders and projects, over C#, Java, Python and TypeScript code and every project's package files; the last two compare with the default branch, and each finding names its rule, its reason and what to do instead.
- New Feature: Layers with May Depend On arrows, placed on the folders and projects holding each layer's code, so code using a layer it may not depend on, through an import, a qualified name or a project reference, is a finding in any language.
- New Feature: Contract Compatibility: the HTTP endpoints and messages served under a folder or project change only additively since the default branch, compared as modelled, with deprecated and preview versions free to go, and a message's removed field a break only where a subscriber in the solution reads it.
