### Version 1.3.0

- Improvement: Updated NuGet package versions:
  - `Quartz` 4.7.3 → 4.10.0
  - `Quartz.AspNetCore` 4.7.3 → 4.10.0 (net11.0, net10.0); 3.22.10 → 3.22.14 (net9.0, net8.0, net7.0, net6.0)
  - `Quartz.Extensions.Hosting` 4.7.3 → 4.10.0 (net11.0, net10.0); 3.22.10 → 3.22.14 (net9.0, net8.0, net7.0, net6.0)

> ⚠️ **BREAKING CHANGES**
>
> Quartz 4.10 refuses full month or day names in cron expressions (`JANUARY`, `MON-FRIDAY`) and changes what `JAN/2` means, so check the cron values on your scheduled jobs; a hand-added ADO.NET job store also needs the 4.9 and 4.10 schema migrations. For details see the [Quartz 4.x migration guide](https://www.quartz-scheduler.net/documentation/quartz-4.x/migration-guide.html#upgrading-from-4-9-to-4-10).

### Version 1.2.0

- Improvement: Projects that target only `.NET 10` or later now use Quartz.NET 4.7.3 (`Quartz.AspNetCore` for web projects, the core `Quartz` package otherwise), and Scheduled Jobs implement the Quartz 4 `IJob` (`ValueTask Execute(IJobExecutionContext, CancellationToken)`). Command-publishing jobs forward the token, and the hand-written body of any other job is kept when its signature changes. Existing `Quartz.Extensions.Hosting` and `Quartz.Extensions.DependencyInjection` references are removed, since Quartz 4 folds them into `Quartz`. With central package management, their now-unused `PackageVersion` entries stay in `Directory.Packages.props` and can be deleted. `.NET 8` and `.NET 9` projects, and projects that also target an earlier framework, are unchanged and stay on Quartz 3.22.10. See the [Quartz 4 migration guide](https://www.quartz-scheduler.net/documentation/quartz-4.x/migration-guide.html) for changes outside the generated code: hand-written listeners, ADO.NET job store schema, stricter cron parsing.

### Version 1.1.0

- Fixed: Scheduled Jobs that publish a command failed to generate when `Intent.Application.Mediator` is installed. The job now sends the command with Mediator's `ISender`.
- Improvement: Updated NuGet package versions:
  - `Quartz.AspNetCore` 3.18.2 → 3.22.10
  - `Quartz.Extensions.Hosting` 3.18.2 → 3.22.10

### Version 1.0.16

- Improvement: Upgraded to properly leverage the newer `EmitOrPublish` API so as to be able support advanced Codebase Structure scenarios.

### Version 1.0.15

- Improvement: Updated NuGet package versions.
- Fixed: `Quartz` was mis-spelt on the hint text for the `Scheduling` stereotype's `Cron Schedule` property.

### Version 1.0.14

- Fixed: Minimum client version.

### Version 1.0.13

- Fixed: Quartz configuration now only includes scheduled jobs that have the Scheduling stereotype applied.

### Version 1.0.12

- Improvement: Updated NuGet package versions.

### Version 1.0.11

- Improvement: Updated module documentation to use centralized documentation site.

### Version 1.0.10

- Improvement: Updated NuGet package versions.

### Version 1.0.9

- Improvement: Handlers with no auto-implementation will now generate with an `IntentManaged` Body mode of Merge and their `throw new NotImplemented()` statements have been commented with [IntentInitialGen to prevent them from returning when deleted](https://docs.intentarchitect.com/articles/application-development/code-management/code-management-csharp/code-management-csharp.html#the--intentinitialgen-instruction). (Note: A side effect of this improvement is that entries may appear in the Customizations tab of the Software Factory or existing entries may no longer be approved and they will need to reviewed).

### Version 1.0.8

- Improvement: Added stereotype descriptions in preperation for Intent Architect 4.5.

### Version 1.0.7

- Improvement: Updated NuGet package versions.

### Version 1.0.6

- Improvement: Included module help topic.

### Version 1.0.5

- Improvement: Updated NuGet package versions.

### Version 1.0.4

- Improvement: Updated module NuGet packages infrastructure.

### Version 1.0.3

- Improvement: Updated NuGet packages to latest stables.

### Version 1.0.2

- Fixed: Fixed template name spelling mistake, also made template role more distinct.

### Version 1.0.1

- Improvement: Added `DisallowConcurrentExecution` modeling setting on Scheduled Jobs.
- Fixed: `IntentManaged` attributes on the Job Class.

### Version 1.0.0

New Feature: Module release.
