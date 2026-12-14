# Context: Intent.Dapr.AspNetCore.Pubsub

## Purpose
Generates Dapr pub/sub messaging: the event bus, subscriptions and the pub/sub component.

## Invariants & Constraints
- **The `Intent.Dapr.AspNetCore` dependency floor must stay at 2.1.0 or above (3.1.2).** A fresh install installs the
  declared minimum, not the latest. `Intent.Dapr.AspNetCore` 2.0.x ships a `visual-studio-projects` installation
  config for the retired Visual Studio designer; 2.1.0 is the first version that writes to the Codebase Structure
  designer. With the old 2.0.2 floor, a new application got 2.0.x and the Software Factory failed with "Cannot create
  RootFolderModel". 2.1.0 rather than 2.2.0 because 2.2.0 needs client 5.1, and this module still supports 4.5.18. The
  floor is hand-added in the `.imodspec`; the same rule applies to the StateManagement, Bindings.Cron and Secrets
  satellites (see `Intent.Dapr.AspNetCore.StateManagement`'s `CONTEXT.md`).

## Known gaps
- **No declared dependency for the `Application.Command.Interface` role (pre-existing, left as is on 2026-11-30).**
  `EventInterfaceTemplate` extends `GetTypeName("Application.Command.Interface")` with no fallback, and also hard-codes
  MediatR's `IRequest`. The role comes from `Intent.Application.MediatR` or `Intent.Application.Wolverine`, and the
  `.imodspec` declares neither, so installing this module into a bare application fails generation with "Could not
  find template from dependency: TemplateId / Role = Application.Command.Interface". Not fixed: every real Dapr
  application comes from the Dapr architecture template, which includes MediatR, and choosing which module to require
  is a design decision.
