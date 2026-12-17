# Intent.Hangfire — Context

## Module Interactions

- **Dispatcher for command-publishing jobs (MediatR or Mediator).** A Hangfire Job linked to a command looks up the command through the `Application.Contract.Command` role, which both `Intent.Application.MediatR` and `Intent.Application.Mediator` (from `1.0.1-pre.0`) fill. The template picks the `ISender` from the template that answered: `Intent.Application.Mediator.CommandModels` gives `Mediator.ISender`, anything else `MediatR.ISender`. The id is a string, with no project reference to the Mediator module, the same seam `Intent.QuartzScheduler` uses (from `1.0.17-pre.0`). Renaming or moving that template in Mediator's Module Builder breaks this silently. Added in `1.0.14-pre.0` (2026-11-09); before that the job always emitted `using MediatR` and did not compile under Mediator. `Intent.Application.Mediator` detects this module and installs `1.0.14-pre.0` or later.
- **The lookup runs in `OnBuild`, not the constructor.** Before 1.0.14 the method lambda called `GetTypeName` on the role during construction, which depends on template registration order and fails outright when no template fills the role. Lookups belong in build callbacks.
- **Tested in** `Tests/TestMediator.Hangfire` (Mediator) and `Tests/Hangfire.Tests` (MediatR).

## Invariants & Constraints

- **On .NET 10 and later, SQL Server storage registers `Microsoft.Bcl.Cryptography` next to `Microsoft.Data.SqlClient`.** SqlClient 8.x (the .NET 10+ row from 1.2.0) depends on `Microsoft.Bcl.Cryptography >= 10.0.15`, and NuGet resolves that lowest version, which GHSA-jhxf-6qff-p2jg covers. The modelled 10.0.16 (11.0.1 on .NET 11) overrides it. SqlClient 7.1.x on .NET 8/9 resolves an unaffected 8.0.0/9.0.x, so the pin is .NET 10+ only. Keep the two registrations together in `HangfireConfigurationTemplate.AddSqlServerStorageUseStatement`, and remove the pin once SqlClient depends on a patched version. The same pin is in `Intent.Dapper` and `Intent.Eventing.NServiceBus`. Rejected: keeping .NET 10 on SqlClient 7.1.x, which would drop the SqlClient 8 move.
