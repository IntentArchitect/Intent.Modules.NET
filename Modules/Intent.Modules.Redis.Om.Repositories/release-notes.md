### Version 1.1.1

- Improvement: Updated NuGet package versions:
  - `Microsoft.Extensions.Hosting.Abstractions` 11.0.0 → 11.0.1 (net11.0, net10.0); 10.0.15 → 10.0.16 (net9.0, net8.0); 10.0.15 → 11.0.1 (net7.0, net6.0)

### Version 1.1.0

- Improvement: Updated NuGet package versions:
  - `Microsoft.Extensions.Hosting.Abstractions` 10.0.9 → 11.0.0 (net10.0); 10.0.9 → 10.0.15 (net9.0, net8.0, netstandard2.1)
- Fixed: Generated Redis OM repositories didn't compile (`CS0103 The name 'ReflectionHelper' does not exist`) because the `ReflectionHelper` namespace wasn't imported.
- Fixed: Applications failed at startup with `Fields arguments are missing` (an empty `FT.CREATE` schema) when a document's `Id` had no `Indexed` stereotype. The id is now always indexed.

> ⚠️ **BREAKING CHANGES**
>
> This module update may change behaviour or cause compilation breaks in custom code you have written that relies on Microsoft.Extensions.Hosting v11, where a failing BackgroundService now makes IHost.RunAsync and StopAsync throw. For details see the [Microsoft.Extensions.Hosting 11 breaking change](https://github.com/dotnet/docs/blob/main/docs/core/compatibility/extensions/11/ihost-runasync-stopasync-throw-backgroundservice-failure.md).

### Version 1.0.23

- Improvement: Updated NuGet package versions.

### Version 1.0.22

- Improvement: Updated script to cater for possible null stereotype property value

### Version 1.0.21

- Fixed: Issue when association name wasn't formatted correctly in some scenarios.

### Version 1.0.20

- Improvement: Updated NuGet package versions.

### Version 1.0.19

- Improvement: Improved installation process when multiple persistence technologies are present.

### Version 1.0.18

- Improvement: Updated NuGet package versions.

### Version 1.0.17

- Improvement: Updated module documentation to use centralized documentation site.

### Version 1.0.16

- Improvement: Updated NuGet package versions.

### Version 1.0.15

- Improvement: Updated NuGet package versions.

### Version 1.0.14

- Improvement: Updated NuGet package versions.

### Version 1.0.13

- Improvement: Updated NuGet package versions.

### Version 1.0.12

- Improvement: Updated NuGet package versions.
- Improvement: Removed internal shared project.
- Improvement: Added configuration stereotype to define which querying types the provider supports.

### Version 1.0.11

- Improvement: Updated NuGet package versions.

### Version 1.0.10

- Improvement: Updated NuGet package versions.
- Fixed: Issue with unit of work not being correctly injected into the constructor

### Version 1.0.9

- Improvement: Updated NuGet package versions.
- Improvement: Added stereotype descriptions in preperation for Intent Architect 4.5. 

### Version 1.0.8

- Improvement: Updated NuGet package versions.

### Version 1.0.7

- Improvement: Updated NuGet package versions.

### Version 1.0.6

- Improvement: Updated NuGet package versions.

### Version 1.0.5

- Improvement: Updated NuGet package versions.

### Version 1.0.4

- Improvement: Small updated to module internal code

### Version 1.0.3

- Improvement: Updated module NuGet packages infrastructure.

### Version 1.0.2

- Improvement: Updated NuGet packages to latest stables.

### Version 1.0.1

- Improvement: Changed the Connection String name from `REDIS_CONNECTION_STRING` to `RedisOmConnectionString`.
- Fixed: `RedisConnectionProvider` now uses the `ConnectionMultiplexer` to connect to Redis instead of the connection string directly. This makes the connection string info more consistent with things like Health Checks.

> ⚠️ **NOTE**
> 
> This update will need for the connection string for Redis to no longer have the `redis://` scheme. It should look like this: `localhost:6379`.

### Version 1.0.0

- New Feature: Model document Entities to be persisted in a Redis Stack instance using the [Redis OM (Object Mapper)](https://redis.io/docs/connect/clients/om-clients/stack-dotnet/) library.
