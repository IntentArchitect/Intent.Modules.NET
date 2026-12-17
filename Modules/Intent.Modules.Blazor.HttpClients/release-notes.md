### Version 5.0.1

- Improvement: Updated NuGet package versions:
  - `Microsoft.AspNetCore.WebUtilities` 11.0.0 → 11.0.1 (net11.0); 10.0.15 → 10.0.16 (net10.0); 2.3.14 → 2.3.15 (net7.0, net6.0)
  - `Microsoft.Extensions.Http` 11.0.0 → 11.0.1 (net11.0, net10.0); 10.0.15 → 10.0.16 (net9.0, net8.0); 10.0.15 → 11.0.1 (net7.0, net6.0)
  - `System.Text.Json` 11.0.0 → 11.0.1 (net11.0, net10.0); 10.0.15 → 10.0.16 (net9.0, net8.0); 10.0.15 → 11.0.1 (net7.0, net6.0)

### Version 5.0.0

- Breaking: Requires Intent.Modelers.UI 2.0, and therefore Intent Architect 5.1.0 or later. Installing or updating this module updates the application's User Interface designer to Intent.Modelers.UI 2.0. Generated output is unchanged: proxies modelled with Intent.Modelers.UI.ServiceProxies are found and generated exactly as before.
- New Feature: Modelers.UI 2.0 Proxies generate a client and interface named after the Proxy, with a method per Proxy Operation. A Proxy Operation that calls an Intent backend operation uses that operation's endpoint; one with HTTP Request calls an API Intent doesn't model, using the Proxy's Base URL. See "Modelers.UI 2.0 Proxies" in the README. The `Urls:{application}` setting of a Proxy that calls an Intent backend defaults to that backend application's address, as for Services-designer proxies.
- Changed: A backend operation called from a Proxy Operation no longer also gets an implicit, backend-named client for that call. It still gets one when something else calls it directly.

### Version 4.2.1

- Improvement: Removed the unused registration for the deprecated `IdentityModel.AspNetCore` NuGet package. No generated project referenced it. Client access token management is configured by `Intent.Integration.HttpClients`, which uses `Duende.AccessTokenManagement` on .NET 8+.

### Version 4.2.0

- New Feature: Service proxies call `QUERY` operations with the HTTP `QUERY` method and send the body as JSON.
- Improvement: Updated NuGet package versions:
  - `Microsoft.AspNetCore.WebUtilities` 10.0.9 → 10.0.15 (net10.0); 9.0.17 → 9.0.23 (net9.0); 8.0.28 → 8.0.34 (net8.0); 2.3.11 → 2.3.14 (netstandard2.0)
  - `Microsoft.Extensions.Http` 10.0.9 → 11.0.0 (net10.0); 10.0.9 → 10.0.15 (net9.0, net8.0, netstandard2.0)
  - `System.Text.Json` 10.0.9 → 11.0.0 (net10.0); 10.0.9 → 10.0.15 (net9.0, net8.0, netstandard2.0)
- Improvement: Added .NET 11 NuGet package versions.

### Version 4.1.4

- Improvement: `HttpClientConfiguration` now also generates an `AddApiAuthorizationHandler` method when a proxy requires authorization, letting each host attach its own authorization handler instead of sharing the WebAssembly-only one that `AddHttpClients` attaches by default. Output is unchanged unless a module (such as Intent.Blazor.Authentication) opts into it.

### Version 4.1.3

- Fixed: Software Factory no longer crashes when generating service proxies in an application with no appsettings.json.

### Version 4.1.2

- Improvement: Updated NuGet package versions.

### Version 4.1.1

- Fixed: Added additional null check when dealing with nullable collection parameters.

### Version 4.1.0

- Improvement: Updated module dependencies.
- Fixed: Services secured by default will now correctly propagate to HttpClients.

### Version 4.0.22

- Improvement: Updated NuGet package versions.

### Version 4.0.21

- Improvement: Updated NuGet package versions.

### Version 4.0.20

- Improvement: Updated module documentation to use centralized documentation site.

### Version 4.0.19

- Improvement: Updated NuGet package versions.

### Version 4.0.18

- Fixed: Nullable primitive return types (non wrapped as json responses) caused un-compilable code.
- Fixed: Complex types for Query strings can better deal with nested collection fields.

### Version 4.0.17

- Improvement: Added support for a proxy URL to automatically be set in `appsettings.json`
- Improvement: Updated NuGet package versions.
- Improvement: adding using clause for `HttpRequestMessage` in `HttpCLient`s.

### Version 4.0.16

- Improvement: Service proxies will now generate within any folders they are modelled within.

### Version 4.0.15

- Improvement: Updated NuGet package versions.

### Version 4.0.14

- Fixed: Correct variable path used when invoking an external service and mapping to entity

### Version 4.0.13

- Improvement: Updated referenced packages.
- Fixed: Variable names are unique when multiple collection parameters are present on endpoint

### Version 4.0.12

- Improvement: Updated NuGet package versions.

### Version 4.0.11

- Improvement: Now supports generation of implicit service proxies for "Call Service Operation Action" relationships directly to HTTP Endpoints.

### Version 4.0.10

- Improvement: Updated NuGet package versions.

### Version 4.0.9

- Improvement: Updated NuGet package versions.

### Version 4.0.8

- Fixed: `Content-length` parameter now set correctly when creating a proxy service.

### Version 4.0.7

- Improvement: Updated NuGet package versions.

### Version 4.0.6

- Improvement: Updated NuGet package versions.

### Version 4.0.5

- Fixed: `Create` method on `DtoContracts` will now used the default values from the original `Command/Query`.

### Version 4.0.4

- Improvement: Included module help topic.

### Version 4.0.3

- Improvement: Updated module icon

### Version 4.0.2

- Improvement: Improvements in generated http client code: recommended implementation of `IDisposable pattern`, `JsonSerializerOptions` only added if required, as well as small synatax updates
- Improvement: Default values set on non-nullable properties on `HttpClientRequestException`
- Improvement: MediaType `constant` defined and reused in http client, instead of duplicated string literals
- Improvement: Updated NuGet package versions.

### Version 4.0.1

- Improvement: Generated code is more aligned with best practices

### Version 4.0.0

TODO

### Version 3.1.8

- Fixed: HttpClients are able to generate into `netstandard2.*` projects.

### Version 3.1.7

- Improvement: Improved content type filter int the `HttpClientRequestException`.

### Version 3.1.6

- Improvement: Updated module NuGet packages infrastructure.

### Version 3.1.5

- Improvement: Proxies now respecting Applications Services `Serialize Enums as Strings` setting.

### Version 3.1.4

- Improvement: Added shared template infrastructure to support service proxies being able to respect `Serialize Enum as String` setting.

### Version 3.1.3

- Improvement: Updated the logic which converts types to query parameters to be more standard in how it coverts types to string.

### Version 3.1.2

- Improvement: Added support for deserializing ProblemDetails for client HTTP calls.

### Version 3.1.1

- Improvement: File transfer ( upload / download ) support.
- Improvement: Improved internal processes for working with Service Proxies.

### Version 3.1.0

- Improvement: Underlying proxy templates updated to support alternate Metadata models.
- Improvement: Upgraded Microsoft.Extensions.Http NuGet package to version 8.0.0

### Version 3.0.3

- Fixed: Bug in HttpClient where the query string was not correctly handling a collection type.

### Version 3.0.2

- Improvement: Will now respect query string parameter names as introduced in [`Intent.Metadata.WebApi` version `4.3.2`](https://github.com/IntentArchitect/Intent.Modules/blob/development/Modules/Intent.Modules.Metadata.WebApi/release-notes.md#version-432).
- Fixed: Removed unnecessary dependency on the `Intent.Application.FluentValidation` module.

### Version 3.0.1

- Improvement: Will now generate `PagedResult<TData>` if used by any mapped service proxies.

### Version 3.0.0

- Improvement: Generation of `System.ComponentModel.DataAnnotations` attributes on DTOs has now been broken out into its own `Intent.Blazor.HttpClients.Dtos.DataAnnotations` module.
- Improvement: Updated module to work with `Intent.Blazor.WenAssembly` module.
- Improvement: Enhanced the way the generated proxies are dealing with DTO parameters in the query to align with ASP.Net Core behaviour.

### Version 2.0.4

- Improvement: Changed default proxy encoding to UTF8 as Default can be inconsistent (https://learn.microsoft.com/dotnet/api/system.text.encoding.default).
- Improvement: Added better out the box support for generating proxies into `netstandard` projects.

### Version 2.0.3

- Improvement: Renamed the `request` variable as it would conflict with developers who would use that name for their service parameters.

### Version 2.0.2

- Fixed: `ReadToEndAsync` doesn't have a parameter in .NET 6 to receive a `CancellationToken`.

### Version 2.0.1

- Fixed: Nullability related compiler warnings.

### Version 2.0.0

> ⚠️ **NOTE**
>
> This module update will change the locations and namespaces of already generated service proxy `DTO`s and `Enum`s. If you are using these `DTO`s or `Enum`s in files not generated by this module, then you will likely encounter compilation errors due to now out of date using directives.

- Updated to use latest Service Proxy modules.
- Because it's possible for multiple service proxies to use a particular `DTO` or `Enum`, they are now generated into a folder structure per their source package.
- The `Template Output`s for `DTO` and `Enum` templates will now by default be placed in a `Contracts` folder in the designer. If you are upgrading this module from an earlier version then you may want to consider manually moving these `Template Output`s into a `Contracts` folder in the `Visual Studio` Designer.
- Service Interfaces will no longer be suffixed with `Service` or have suffixes automatically removed.

### Version 1.0.1

- Fixed: Not all referenced enums were being generated.
