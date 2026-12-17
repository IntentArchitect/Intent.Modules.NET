### Version 1.1.2

- Improvement: Updated NuGet package versions:
  - `Microsoft.Extensions.Logging` 10.0.9 → 11.0.1 (net11.0, net10.0); 10.0.9 → 10.0.16 (net9.0, net8.0)

### Version 1.1.1

- Improvement: The `mediator-domain-event-handler` skill is shorter: repeated sections are gone and each rule is stated once. It keeps the rules on scope (change only what the task needs), domain language and following similar handlers. It also still tells the agent to read the handler, its events and the domain types it touches before writing, and before finishing to check that every modelled association is implemented and review its code against every rule.

### Version 1.1.0

- Fixed: The handler skill told agents to search for a `// IntentInitialGen` marker that generated stubs never contain; it now looks for bodies that still throw `NotImplementedException`.

### Version 1.0.0

- New Feature: Initial release. Domain events dispatched through Mediator: every modelled handler gets a stub, and your AI agent writes how it reacts.
