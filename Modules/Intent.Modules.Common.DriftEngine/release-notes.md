### Version 2.0.0

- New Feature: Must Be Modelled rules replace the Drift Check stereotype. Each is an element on a Codebase Structure folder or project, covering the code below it, with its exceptions as child elements; updating converts an existing Drift Check, and severity overrides are gone.
- New Feature: The Codebase Structure's C# projects are checked against the project files, so a modelled project with no project file, or a project added by hand, is drift.
- New Feature: Known violations: a committed list per rule turns it on over existing code without reporting what the code already breaks, and the Software Factory stages the list shrinking as each is fixed.
- New Feature: Policy rule types: a module adds a rule type with settings of its own, run once per rule element, reading the names the code refers to in C#, Java, Python and TypeScript and the packages and projects every NuGet, npm, Maven, Gradle and PyPI package file declares, and comparing with the default branch through git for a rule about changes, including the application's model there and the other applications of its solution.
- New Feature: Every language reader records comments, catch blocks and suppressions with their reasons, and a rule can read what an element's code creates, updates or deletes, for rules about code hygiene and queries that must not write.
- New Feature: An architecture guidance file for AI agents, `.agents/instructions/architecture-guidance-<application>.md`, listing every rule with where it applies, why and what to do instead, written from the rule elements on every run.
- Fixed: a Minimal API endpoint mapped in a helper method that is given the route group made the drift engine fail; it is now read with the group's route.

### Version 1.0.0

- New Feature: The drift engine. It compares the Domain and Services designers' models with hand-written C#, only within the code a `Drift Scope` on the Codebase Structure designer puts in scope, and reports each difference in the application's drift report through Intent.Common.DriftReporting. It reads code and never writes it.
