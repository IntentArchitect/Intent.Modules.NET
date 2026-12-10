### Version 2.0.0

- New Feature: Must Be Modelled rules replace the Drift Check stereotype. Each is an element in the Guardrails element of a Codebase Structure folder, project or Root Folder, covering the code below it, choosing which kinds of code must be modelled (files, types, members, interactions, exposed types, values), with its exceptions as child elements; updating converts an existing Drift Check, and severity overrides are gone.
- Improvement: Unmodelled indexes are reported for JPA and SQLAlchemy as for EF Core, and SQLAlchemy's `Index(...)` and `UniqueConstraint(...)` are checked against the model's indexes.
- Improvement: Java Commands and Queries are checked as C#'s are: their result and handler through Pipelinr, their fields' Validations against Bean Validation annotations, and their HTTP settings against the Spring MVC handler that dispatches them.
- New Feature: The Codebase Structure's C# projects are checked against the project files, so a modelled project with no project file, or a project added by hand, is drift.
- New Feature: Known violations: a committed list per rule turns it on over existing code without reporting what the code already breaks, and the Software Factory stages the list shrinking as each is fixed.
- New Feature: Decisions: what a person accepts that a rule reports, such as a new package or a contract break, goes on the rule's committed decision list with who accepted it and when, and stays there as the record.
- Improvement: The files a stack's own tools write (launch settings, app settings, lock files, solution files, Dockerfiles) and the package files the package rules read are no longer reported as files nothing reads.
- New Feature: Policy rule types: a module adds a rule type with settings of its own, run once per rule element, reading the names the code refers to in C#, Java, Python and TypeScript and the packages and projects every NuGet, npm, Maven, Gradle and PyPI package file declares, and comparing with the default branch through git for a rule about changes, including the application's model there and the other applications of its solution.
- New Feature: Every language reader records comments, catch blocks and suppressions with their reasons, and a rule can read what an element's code creates, updates or deletes, for rules about code hygiene and queries that must not write.
- New Feature: Must Be Modelled's Interactions reports what a Command, Query or Operation creates, updates or deletes in the Domain that no Entity Action states, and what it reads when reading is its whole job, in every language.
- New Feature: An architecture guidance file for AI agents, `.agents/instructions/architecture-guidance-<application>.md`, listing every rule with where it applies and what to do instead, written from the rule elements on every run.
- Fixed: Java code adopted as it is was reported for a JPA key on a `@MappedSuperclass` base, an Update Entity Action to an operation, and a unidirectional `@OneToMany` join column; an application added since the default branch failed its change rules; and an unmodelled record component written on one line with modelled ones wasn't reported.
- Fixed: a Minimal API endpoint mapped in a helper method that is given the route group made the drift engine fail; it is now read with the group's route.
- Fixed: unchanged code adopted as it is was reported for an EF Core foreign key named only in `HasForeignKey("OrderId")`, a FluentValidation validator of a modelled command, a validation value the installed modules give no stereotype for, and a Minimal API lambda returning what a MediatR request it sends returns.

### Version 1.0.0

- New Feature: The drift engine. It compares the Domain and Services designers' models with hand-written C#, only within the code a `Drift Scope` on the Codebase Structure designer puts in scope, and reports each difference in the application's drift report through Intent.Common.DriftReporting. It reads code and never writes it.
