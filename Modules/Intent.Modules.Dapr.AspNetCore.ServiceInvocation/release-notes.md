### Version 2.4.2

- Improvement: Updated NuGet package versions:
  - `Microsoft.AspNetCore.Http` 2.3.14 → 2.3.15
  - `Microsoft.AspNetCore.Http.Extensions` 2.3.14 → 2.3.15
  - `Microsoft.AspNetCore.WebUtilities` 11.0.0 → 11.0.1 (net11.0); 10.0.15 → 10.0.16 (net10.0); 2.3.14 → 2.3.15 (net7.0, net6.0)
  - `Microsoft.Extensions.Http` 11.0.0 → 11.0.1 (net11.0, net10.0); 10.0.15 → 10.0.16 (net9.0, net8.0); 10.0.15 → 11.0.1 (net7.0, net6.0)
  - `System.Text.Json` 11.0.0 → 11.0.1 (net11.0, net10.0); 10.0.15 → 10.0.16 (net9.0, net8.0); 10.0.15 → 11.0.1 (net7.0, net6.0)
- Fixed: A Perform Invocation to a Command or Query in another application, called through its HTTP proxy, now returns the result. The handler used to get `// TODO: Implement return type mapping...` and a `NotImplementedException` instead. A paged result still gets them, as the proxy has its own `PagedResult` type to map from.

### Version 2.4.1

- Improvement: Removed the unused registration for the deprecated `IdentityModel.AspNetCore` NuGet package. No generated project referenced it.

### Version 2.4.0

- New Feature: Service invocation proxies call `QUERY` operations with the HTTP `QUERY` method and send the body as JSON.
- Improvement: Updated NuGet package versions:
  - `Dapr.Client` 1.18.4 → 1.19.1
  - `Microsoft.AspNetCore.Http` 2.3.11 → 2.3.14
  - `Microsoft.AspNetCore.Http.Extensions` 2.3.11 → 2.3.14
  - `Microsoft.AspNetCore.WebUtilities` 10.0.9 → 10.0.15 (net10.0); 9.0.17 → 9.0.23 (net9.0); 8.0.28 → 8.0.34 (net8.0); 2.3.11 → 2.3.14 (netstandard2.0)
  - `Microsoft.Extensions.Http` 10.0.9 → 11.0.0 (net10.0); 10.0.9 → 10.0.15 (net9.0, net8.0, netstandard2.0)
  - `System.Text.Json` 10.0.9 → 11.0.0 (net10.0); 10.0.9 → 10.0.15 (net9.0, net8.0, netstandard2.0)
- Improvement: Added .NET 11 NuGet package versions.

### Version 2.3.3

- Improvement: Updated NuGet package versions.

### Version 2.3.2

- Improvement: Internal refactoring.

### Version 2.3.0

- Improvement: Updated Dependencies and versions.
- Fixed: Services secured by default will now correctly propagate to HttpClients.

### Version 2.2.31

- Fixed: Resolved code generation failure when performing invocations to external HTTP services where the target command/query has multiple parameters (2+) and returns a collection type. The mapping system now correctly generates object initializer syntax for multi-parameter commands regardless of their return type.

### Version 2.2.30

- Improvement: Updated NuGet package versions.

### Version 2.2.29

- Improvement: Updated NuGet package versions.

### Version 2.2.28

- Improvement: Documentation and ProjectUrl link added.

### Version 2.2.27

- Improvement: Updated NuGet package versions.
- Fixed: Null-reference exception check added when inspecting service proxy elements for configuration.

### Version 2.2.26

- Fixed: Nullable primitive return types (non wrapped as json responses) caused un-compilable code.

### Version 2.2.25

- Improvement: Updated NuGet package versions.
- Improvement: adding using clause for `HttpRequestMessage` in `HttpCLient`s.

### Version 2.2.24

- Improvement: Updated NuGet package versions.

### Version 2.2.23

- Fixed: Correct variable path used when invoking an external service and mapping to entity

### Version 2.2.22

- Improvement: Updated NuGet package versions.

### Version 2.2.21

- Improvement: Now supports generation of implicit service proxies for "Perform Invocation" relationships to HTTP Endpoints.

### Version 2.2.20

- Improvement: Updated NuGet package versions.

### Version 2.2.19

- Improvement: Updated NuGet package versions.

### Version 2.2.18

- Improvement: Updated NuGet package versions.
- Fixed: `Content-length` parameter now set correctly when creating a proxy service.

### Version 2.2.17

- Improvement: Updated NuGet package versions.

### Version 2.2.16

- Improvement: Updated NuGet package versions.

### Version 2.2.15

- Improvement: Only required Nuget packages are installed.

### Version 2.2.14

- Improvement: Updated NuGet package versions.

### Version 2.2.13

- Improvement: Improvements in generated http client code: recommended implementation of `IDisposable pattern`, `JsonSerializerOptions` only added if required, as well as small synatax updates
- Improvement: Default values set on non-nullable properties on `HttpClientRequestException`
- Improvement: MediaType `constant` defined and reused in http client, instead of duplicated string literals

### Version 2.2.12

- Improvement: Removed direct dependency on `Intent.Dapr.AspNetCore`, so it can be used for Stand-alone proxy generation.
- Improvement: Generated code is more aligned with best practices
- Improvement: Updated module icon.
- Fixed: Removes Proxy Package template, as it's being added by another modules.

### Version 2.2.11

- Fixed: HttpClients are able to generate into `netstandard2.*` projects.

### Version 2.2.10

- Improvement: improved content type filter int the `HttpClientRequestException`.

### Version 2.2.9

- Improvement: Updated module NuGet packages infrastructure.

### Version 2.2.8

- Improvement: Updated NuGet packages to latest stables.

### Version 2.2.7

- Improvement: Proxies now respecting Applications Services `Serialize Enums as Strings` setting.

### Version 2.2.6

- Improvement: Added shared template infrastructure to support service proxies being able to respect `Serialize Enum as String` setting.

### Version 2.2.5

- Improvement: Updated the logic which converts types to query parameters to be more standard in how it coverts types to string.

### Version 2.2.4

- Improvement: Improved internal module code.

### Version 2.2.3

- Improvement: Added support for deserializing ProblemDetails for client HTTP calls.

### Version 2.2.2

- Improvement: Added support for Dapr Http Client URL configuration.

### Version 2.2.1

- Improvement: File transfer ( upload / download ) support.
- Improvement: Improved internal processes for working with Service Proxies.

### Version 2.2.0

- Improvement: Underlying proxy templates updated to support alternate Metadata models.
- Improvement: Upgraded Microsoft.Extensions.Http NuGet package to version 8.0.0

### Version 2.1.0

- Improvement: Added support for configuring headers in HttpClient requests either through request header propagation.
- Improvement: Dapr HttpClient construction is now done using the HttpClientBuilder paradigm, to better support extension.

### Version 2.0.8

- Fixed: Bug in HttpClient where the query string was not correctly handling a collection type.

### Version 2.0.7

- Improvement: Will now respect query string parameter names as introduced in [`Intent.Metadata.WebApi` version `4.3.2`](https://github.com/IntentArchitect/Intent.Modules/blob/development/Modules/Intent.Modules.Metadata.WebApi/release-notes.md#version-432).

### Version 2.0.6

- Improvement: Will now generate `PagedResult<TData>` if used by any mapped service proxies.

### Version 2.0.5

- Improvement: Enhanced the way the generated proxies are dealing with DTO parameters in the query to align with ASP.Net Core behaviour.

### Version 2.0.4

- Improvement: Changed default proxy encoding to UTF8 as Default can be inconsistent(https://learn.microsoft.com/en-us/dotnet/api/system.text.encoding.default).
- Improvement: Added better out the box support for generating proxies into `netstandard` projects.

### Version 2.0.3

- Improvement: Renamed the `request` variable as it would conflict with developers who would use that name for their service parameters.

### Version 2.0.2

- Fixed: `ReadToEndAsync` doesn't have a parameter in .NET 6 to receive a `CancellationToken`.

### Version 2.0.1

- Fixed: Nullability related compiler warnings.
- Fixed: Dependency on `Intent.Application.Contracts.Clients` was not for version `.5.0.0`.

### Version 2.0.0

> ⚠️ **NOTE**
>
> This module depends on a new major version of `Intent.Application.Contracts.Clients` which may cause breaking changes to your codebase. Refer to [its release notes](https://github.com/IntentArchitect/Intent.Modules.NET/blob/development/Modules/Intent.Modules.Application.Contracts.Clients/release-notes.md#version-500) for more information.

- Updated to use latest Service Proxy modules.

### Version 1.1.0

- Service references will allow operation selection for generating DAPR HTTP clients.

### Version 1.0.3

- Add nullable annotations to reduce C# warnings generated when compiling.

### Version 1.0.2

- Updated dependencies and supported client versions to prevent warnings when used with Intent Architect 4.x.

### Version 1.0.1

- Refactored to use `IHttpEndpoint` abstraction available from `Intent.Modelers.Types.ServiceProxies` version 4+.
