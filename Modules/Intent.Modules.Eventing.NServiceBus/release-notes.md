### Version 1.2.0

- Improvement: Updated NuGet package versions:
  - `Microsoft.Data.SqlClient` 7.1.1 → 8.0.0 (net11.0, net10.0); 7.1.1 → 7.1.2 (net9.0, net8.0, net7.0, net6.0)
  - `NServiceBus` 10.2.9 → 10.2.11 (net11.0, net10.0); 9.2.12 → 9.2.13 (net9.0, net8.0)
  - `NServiceBus.Persistence.Sql` 9.0.6 → 9.1.1 (net11.0, net10.0); 8.3.4 → 8.3.6 (net9.0, net8.0)
  - `NServiceBus.Persistence.Sql.TransactionalSession` 9.0.6 → 9.1.1 (net11.0, net10.0); 8.3.4 → 8.3.6 (net9.0, net8.0)
  - `NServiceBus.RabbitMQ` 11.2.1 → 11.2.2 (net11.0, net10.0); 10.1.8 → 10.1.9 (net9.0, net8.0)
  - `NServiceBus.Transport.AzureServiceBus` 6.5.1 → 6.6.2
  - `NServiceBus.Transport.SqlServer` 9.1.1 → 9.3.0
- Improvement: .NET 10 and later projects that use SQL or NHibernate persistence also reference `Microsoft.Bcl.Cryptography` 10.0.16 (11.0.1 on .NET 11) directly, so `Microsoft.Data.SqlClient` 8 does not resolve the 10.0.15 covered by [GHSA-jhxf-6qff-p2jg](https://github.com/advisories/GHSA-jhxf-6qff-p2jg).
- Fixed: with the transactional outbox enabled, the generated SQL Server and Azure Service Bus transports now run in `ReceiveOnly` transaction mode, as the Learning Transport already did. The outbox requires it, and the endpoint previously failed at startup with "Outbox requires transport to be running in ReceiveOnly mode". They set it only when the outbox is really configured (Enable Outbox on and Persistence set to SQL Persistence or NHibernate), so applications that already start are unaffected.

> ⚠️ **BREAKING CHANGES**
>
> Applications on .NET 10 or later move to Microsoft.Data.SqlClient 8, which changes connection behaviour: pool waits now count against the connect timeout, `MultiSubnetFailover` defaults to true, SQL Server 2005 is no longer supported and Azure.Identity 1.21.0 or later is required. For details see the [Microsoft.Data.SqlClient 8.0 release notes](https://github.com/dotnet/SqlClient/blob/main/release-notes/8.0/8.0.0.md).

### Version 1.1.0

- Improvement: Updated NuGet package versions:
  - `Microsoft.Data.SqlClient` 7.0.2 → 7.1.1
  - `NServiceBus` 10.2.7 → 10.2.9
  - `NServiceBus.Persistence.Sql` 9.0.2 → 9.0.6 (net10.0); 8.3.2 → 8.3.4 (net8.0)
  - `NServiceBus.Persistence.Sql.TransactionalSession` 9.0.2 → 9.0.6 (net10.0); 8.3.2 → 8.3.4 (net8.0)
  - `NServiceBus.Transport.AzureServiceBus` 6.4.1 → 6.5.1 (net10.0); 5.1.3 → 5.1.5 (net8.0)
  - `NServiceBus.Transport.SqlServer` 9.1.0 → 9.1.1

### Version 1.0.4

- Improvement: Applications dispatching through `Intent.Application.Mediator` now have the Mediator message-bus flush behaviour removed from the pipeline when the outbox is enabled, as already done for MediatR, so messages are not flushed twice.
- Fixed: with the transactional outbox enabled, the generated Learning Transport now runs in `ReceiveOnly` transaction mode. The outbox requires it, and the Learning Transport defaults to a mode the outbox rejects at startup.

### Version 1.0.3

- Fixed: Now that `Intent.Application.Wolverine` generates its own message bus flush middleware, selecting NServiceBus's transactional outbox in a Wolverine-dispatched application would have double-flushed events (once via the middleware, once via the `DbContext.SaveChanges` splice). `NServiceBusMessageBusInteropExtension` now strips the Wolverine flush middleware when the outbox is enabled, matching the existing behaviour for MediatR and ServiceContract dispatch.

### Version 1.0.2

- Fixed: The generated `using NServiceBus;` was nondeterministically stripped or kept depending on whether `obj`/`bin` existed. NServiceBus now registers itself as an implicit using directly, so generation is consistent regardless of build state.


### Version 1.0.1

- Improvement: Shortened and clarified the Module Settings hints for `Recoverability Policy`, `Persistence`, `Enable Outbox`, `Enable Audit Queue`, and `Enable Instance Identification`.
- Improvement: Updated NuGet package versions.


### Version 1.0.0

- New Feature: License Path support — optional `NServiceBus:LicensePath` appsetting; calls `endpointConfiguration.LicensePath(path)` when present, allowing NServiceBus license files to be specified per environment without code changes.
- New Feature: NHibernate Persistence — new `NHibernate` option on the `Persistence` setting (previously `OutboxPattern`) using `NServiceBus.NHibernate`. Enables saga, subscription, and outbox storage via NHibernate.
- Improvement: `OutboxPattern` setting renamed to `Persistence` with a dedicated `Enable Outbox` checkbox. This separates persistence provider selection from outbox enablement, allowing NHibernate persistence without the outbox.
- New Feature: Audit Queue support — `Enable Audit Queue` setting; when enabled, generates `AuditProcessedMessagesTo` configuration driven by `NServiceBus:AuditQueue` (required) and `NServiceBus:AuditTimeToBeReceived` (optional TimeSpan).
- New Feature: Instance Identification support — `Enable Instance Identification` setting; when enabled, generates `UniquelyIdentifyRunningInstance().UsingNames(instanceId, endpointName)` for Particular Service Platform monitoring, driven by `NServiceBus:InstanceId`.
- New Feature: Added SQL Server transport option using `NServiceBus.Transport.SqlServer`, with auto-generated `ConnectionStrings:NServiceBus` appsettings entry and queue table creation via `EnableInstallers()`.
- New Feature: NServiceBus integration module supporting transport configuration, message handler generation, recoverability policies, SQL Persistence transactional outbox, and multi-broker co-existence.
- Fixed: NHibernate transactional session open options type renamed from `NHibernateSynchronizedStorageSessionOpenSessionOptions` to `NHibernateOpenSessionOptions` (breaking rename in `NServiceBus.NHibernate.TransactionalSession` v11.x).
- Fixed: Missing `using NServiceBus.Persistence;` in the generated `NServiceBusConfiguration` when NHibernate persistence is selected, causing `UseConfiguration` extension method not to be found.
- Fixed: NHibernate NuGet package versions corrected to `NServiceBus.NHibernate 11.1.0` and `NServiceBus.NHibernate.TransactionalSession 11.1.0` (targeting NServiceBus 10.x on net10.0).
- Fixed: NHibernate persistence now declares the `Microsoft.Data.SqlClient` NuGet dependency. The generated configuration hardcodes `NHibernate.Driver.MicrosoftDataSqlClientDriver`, which is loaded reflectively and was not brought in transitively by `NServiceBus.NHibernate`, causing a runtime `Could not create the driver from NHibernate.Driver.MicrosoftDataSqlClientDriver` startup failure.
