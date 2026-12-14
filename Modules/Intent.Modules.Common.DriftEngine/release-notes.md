### Version 1.0.0

- Improvement: Entity Actions are read many times faster on a large codebase, and the Software Factory log names each step of a run as it starts, each opt-in rule by name, so a long run shows what it is on.
- New Feature: The drift engine. It compares the Domain and Services designers' models with hand-written C#, only within the code a `Drift Scope` on the Codebase Structure designer puts in scope, and reports each difference in the application's drift report through Intent.Common.DriftReporting. It reads code and never writes it.
