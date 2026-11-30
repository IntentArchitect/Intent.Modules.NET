# Context: Intent.Dapr.AspNetCore.Secrets

## Purpose
Generates Dapr secret store configuration and its component.

## Invariants & Constraints
- **The `Intent.Dapr.AspNetCore` dependency floor must stay at 2.1.0 or above (1.1.10).** A fresh install installs the
  declared minimum, not the latest. `Intent.Dapr.AspNetCore` versions before 2.1.0 ship a `visual-studio-projects`
  installation config for the retired Visual Studio designer, and the Software Factory then fails with "Cannot create
  RootFolderModel". 2.1.0 rather than 2.2.0 because 2.2.0 needs client 5.1, and this module still supports 4.3. The
  floor is hand-added in the `.imodspec` (see `Intent.Dapr.AspNetCore.StateManagement`'s `CONTEXT.md`).
