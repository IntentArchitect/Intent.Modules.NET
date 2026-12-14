# Context: Intent.Dapr.AspNetCore.Bindings.Cron

## Purpose
Generates Dapr cron input bindings and their components.

## Invariants & Constraints
- **The `Intent.Dapr.AspNetCore` dependency floor must stay at 2.1.0 or above (1.0.8).** A fresh install installs the
  declared minimum, not the latest. `Intent.Dapr.AspNetCore` versions before 2.1.0 ship a `visual-studio-projects`
  installation config for the retired Visual Studio designer, and the Software Factory then fails with "Cannot create
  RootFolderModel". This module supports only client 5.1 and later, so 2.2.0 would also do; 2.1.0 keeps the four Dapr
  satellites on one floor. The floor is hand-added in the `.imodspec` (see `Intent.Dapr.AspNetCore.StateManagement`'s
  `CONTEXT.md`).
