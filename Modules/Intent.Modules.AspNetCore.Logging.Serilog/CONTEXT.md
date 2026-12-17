# Context: Intent.Modules.AspNetCore.Logging.Serilog

## Purpose

Wires Serilog into a consumer's ASP.NET Core host: it installs `Serilog.AspNetCore`, configures logging in the generated `Program`, and adds the sinks and enrichers chosen in its settings.

## Invariants & Constraints

- **The `Serilog.AspNetCore` row for a .NET major stays on the Serilog major of the same number: .NET 10 on 10.x, .NET 11 on 11.x.** Serilog's major versions track the .NET major. `Serilog.AspNetCore` 11.x depends on `Serilog.Settings.Configuration` 11.x, which depends on `Microsoft.Extensions.DependencyModel` 11.0.0, which depends on `System.Text.Json` 11.0.0. On .NET 10, the SDK prunes a package reference only when its version does not exceed the shared framework's. So `System.Text.Json` 10.0.0, reached through Serilog 10.x, is pruned and the framework's serviced copy runs. 11.0.0 is not pruned: it is restored, flagged by NuGetAudit (GHSA-jhxf-6qff-p2jg, GHSA-mr7c-36pq-2g89, high), and loaded at runtime in place of the framework's copy. Consumers that treat warnings as errors fail to restore.
  - Decided in the December 2026 NuGet bump (module 5.3.11). That bump first moved the net10.0 row to 11.0.1, and the Tests build showed the advisory on 15 .NET 10 API projects. The row went back to 10.0.0, and net11.0 got its own 11.0.1 row.
  - Rejected: keeping 11.0.1 on .NET 10 and pinning `System.Text.Json` 11.0.1, or `Microsoft.Extensions.DependencyModel` 11.0.1, in this module. Either clears the advisory, but .NET 10 apps would then carry .NET 11 `Microsoft.Extensions.*` and `System.Text.Json` packages in place of the framework's own, and the module would own a pin that every later bump has to keep moving.
  - A future bump's inventory will propose 11.x for the net10.0 row again. Move it only within the 10.x line.
  - The netstandard2.1 and netstandard2.0 rows (net6.0 and net7.0 consumers) are on 11.0.1. Those frameworks do not ship `System.Text.Json` 10 or later, so nothing is pruned there with either line, and the 10.x line reached the equally flagged `System.Text.Json` 10.0.0.
