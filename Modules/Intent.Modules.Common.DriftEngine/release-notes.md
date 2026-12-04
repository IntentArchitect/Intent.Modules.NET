### Version 2.0.0

- New Feature: Must Be Modelled rules replace the Drift Check stereotype. Each is an element on a Codebase Structure folder or project, covering the code below it, with its exceptions as child elements; updating converts an existing Drift Check, and severity overrides are gone.
- New Feature: The Codebase Structure's C# projects are checked against the project files, so a modelled project with no project file, or a project added by hand, is drift.

### Version 1.0.0

- New Feature: The drift engine. It compares the Domain and Services designers' models with hand-written C#, only within the code a `Drift Scope` on the Codebase Structure designer puts in scope, and reports each difference in the application's drift report through Intent.Common.DriftReporting. It reads code and never writes it.
