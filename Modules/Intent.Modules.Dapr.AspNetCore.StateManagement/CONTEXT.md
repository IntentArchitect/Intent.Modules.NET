# Context: Intent.Dapr.AspNetCore.StateManagement

## Purpose
Generates the Dapr state store wiring: a Dapr-backed unit of work and repositories, and the state store component.

## Invariants & Constraints
- **The `Intent.Dapr.AspNetCore` dependency floor must stay at 2.1.0 or above (1.2.18).** A fresh install installs
  the declared minimum, not the latest. `Intent.Dapr.AspNetCore` 2.0.x ships a `visual-studio-projects` installation
  config for the retired Visual Studio designer; 2.1.0 is the first version that writes to the Codebase Structure
  designer. With the old 2.0.0 floor, a new application got 2.0.x, its Visual Studio package landed in the Codebase
  Structure designer, and the Software Factory failed with "Cannot create RootFolderModel". 2.1.0 rather than 2.2.0
  because 2.2.0 needs client 5.1, and this module still supports 4.5.18. The floor is hand-added in the `.imodspec`
  (the `.csproj` uses a project reference, which adds nothing); the same rule applies to the Pubsub, Bindings.Cron and
  Secrets satellites.
