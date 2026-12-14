### Version 7.2.3

- Improvement: Generated `BinaryContentFilter` now compiles against both Swashbuckle.AspNetCore 10 and 11, including when the app has implicit usings disabled.

### Version 7.2.2

- Improvement: Controller actions for Commands, Queries and Service Operations whose parameters or return types are a Domain `Data Contract` now generate the Data Contract's type, with a `using` for its namespace.

### Version 7.2.1

- Fixed: A GET or QUERY endpoint with no return type now documents 204 No Content (previously 200) in its response annotations, matching what it returns.
- Fixed: `BinaryContentFilter` no longer generates a redundant null-forgiving operator (`!`) on the just-assigned `RequestBody` that SonarAnalyzer rule S8969 reports, which failed builds with warnings treated as errors.

### Version 7.2.0

- New Feature: Operations modelled with the HTTP `QUERY` verb generate `[HttpQuery]` actions, backed by a generated `HttpQueryAttribute`, and respond like `GET` operations.
- Improvement: Installing or updating this module also updates an installed `Intent.AspNetCore.Swashbuckle` to its first version that describes `QUERY` endpoints.
- Improvement: Added .NET 11 support. With `Swashbuckle.AspNetCore` 11, the generated `BinaryContentFilter` uses the `Microsoft.OpenApi` 3.x API and compiles without nullable warnings.

### Version 7.1.16

- Improvement: `ExceptionFilter.OnException` is now generated with `[IntentManaged(Mode.Fully, Body = Mode.Merge)]`, so you can add your own `case` blocks to the exception `switch` and they are kept when the Software Factory runs again. This requires `Intent.OutputManager.RoslynWeaver` 5.0.2 or later, which is now a dependency: earlier versions added a second copy of the generated `switch` below one you had edited.

### Version 7.1.15

- Improvement: Added default Template Classification and Priorities.

### Version 7.1.14

- Fixed: `BinaryContentFilter` no longer fails the Software Factory when an application has multiple ASP.NET Core projects.
- Improvement: Upgraded to properly leverage the newer `EmitOrPublish` API so as to be able support advanced Codebase Structure scenarios.

### Version 7.1.13

- Fixed: Generated controllers for multi-tenant POST actions no longer add a `Finbuckle.MultiTenant.ITenantInfo tenantInfo` action parameter. Finbuckle has never shipped an MVC model binder for `ITenantInfo`, so ASP.NET Core's API-behavior conventions inferred it as `[FromBody]`, conflicting with the command's own `[FromBody]` parameter ("Only one parameter per action may be bound from body"). The tenant id used in the `CreatedAtAction` route value is now resolved from `IMultiTenantContextAccessor` via `HttpContext.RequestServices` instead.

### Version 7.1.10

- Fixed: Issue with generated code in BinaryContentFilter resulting in null at runtime.

### Version 7.1.9

- Improvement: Updated to work with Microsoft.OpenApi (2.4.1 and up) library version.

### Version 7.1.8

- Improvement: Updated dependencies to latest versions.

### Version 7.1.7

- Improvement: Updated module documentation to use centralized documentation site.

### Version 7.1.6

- Improvement: Internal refactoring.
- Improvement: Added support for having multiple ASP.NET Core projects each with their own controllers, startup files, etc, in the same application.

### Version 7.1.5

- Improvement: `Required` attribute automatically added to qualifying parameter.
- Improvement: Casing of `route` parameters will now match the casing of the method parameter, so binding is successful.

### Version 7.1.4

- Fixed: For Route Parameters: Setting a Command / Query Field or Service Operation Parameter's property `Is Nullable` to `true` will now produce an ASP.NET Core Route Parameter with `?` symbol. e.g. `/api/resource/{nullableParameter?}`

### Version 7.1.3

- Fixed: The `File too large` error message was incorrectly written as `File to large`.

### Version 7.1.2

- Fixed: Traditional service controllers would not respect the "Default API Security" being set to "Secured by default".

### Version 7.1.1

- Improvement: Controller methods will now have `[ProducesResponseType(StatusCodes.Status204NoContent)]` applied to them when its operation returns a nullable non-collection.
- Improvement: `Roles` and `Policies` will now used constants instead of strings, if they are available.
- Fixed: When using multitenancy the create action now has the correct response. 

### Version 7.1.0

- Fixed: Update to the new WebAPI module version to rather make use of the Secure by Default setting for HTTP Clients so that when the setting moves, everything is still intact.

### Version 7.0.0

> ⚠️ **NOTE**
>
> `ControllerDecorator` has been removed and any custom modules which use this decorator will need to be updated to use the `ICSharpFileBuilderTemplate` instead. Please don't hesistate to reach out to our [support](https://github.com/IntentArchitect/Support) should you require any assistance with this.

- Improvement: Support addeded for applying multiple authorization attributes as well as applying authorization attributes from `Secured` stereotypes which are applied to packages. 
- Improvement: An `OpenAPI Settings` Stereotype can now be applied to the types `DTO Field` and `Parameter`, allowing for example values to be set to reflect in the OpenApi spec.
- Improvement: Updated module icon

### Version 6.1.2

- Improvement: Added support for multitenancy `route strategy`
- Improvement: Generated code more aligned with best practices

### Version 6.1.1

- Fixed: `TypeSchemaFilterExtension` class moved from `Intent.AspNetCore.Controllers` to `Intent.AspNetCore.Swashbuckle` module where it belongs as other hosting infrastructure using Swashbuckle can also benefit from it.

### Version 6.1.0

- Fixed: Removed Legacy behaviour where `Services` without `Http Service Settings` stereotypes would result in interpreting the Operations with `Http Settings` to have a base route of `api/[controller]`.

### Version 6.0.12

- Improvement: Added support for customizing `Success Response Code`.
- Fixed: Snag found in the code responsible for generating the AddControllers line in the Startup routine especially when `AddJsonOptions` were introduced.

### Version 6.0.11

- Improvement: Updated module NuGet packages infrastructure.

### Version 6.0.10

- Improvement: The code responsible for generating the AddControllers line in the Startup routine has been enhanced to better identify that statement at runtime.

### Version 6.0.9

- Improvement: Controllers and their operations will now generate `[ApiExplorerSettings(IgnoreApi = <value>]` attributes based on the _OpenAPI Settings_ Stereotype's _Ignore_ property's value.
- Fixed: Issue where Policies where not added to controllers.

### Version 6.0.8

- Fixed: Due to the nature of how GetTypeName resolves namespaces there are cases where ambiguous references still exist and causes compilation errors, this fix forces to re-evaluate a lot of types in this module.

### Version 6.0.7

- Improvement: Application Client Dto type using directives also to be resolved now in Service implementations.

### Version 6.0.6

- Fixed: `ExceptionFilter` will now return `UnauthorizedResult` when `UnauthorizedAccessException` is caught.

### Version 6.0.5

- Improvement: Swagger Schema Filter support, specifically for `DateOnly`.

### Version 6.0.4

- Improvement: Swagger Schema Filter support, specifically for `TimeSpan`.

### Version 6.0.3

- Improvement: File transfer ( upload / download ) support.
- Improvement: Added Service Designer validation - `GET Operations do not support collections on complex objects`.

### Version 6.0.2

- Improvement: Dependent modules changed, version bumped.

### Version 6.0.0

- Improvement: Updated to support use of top-level statements and minimal hosting model improvements introduced in [`Intent.AspNetCore` version 6.0.0](https://github.com/IntentArchitect/Intent.Modules.NET/blob/development/Modules/Intent.Modules.AspNetCore/release-notes.md#version-600).
- Improvement: Added setting for configuring controller JSON serialization options. (with thanks to [@shainegordon](https://github.com/shainegordon) for their [PR](https://github.com/IntentArchitect/Intent.Modules.NET/pull/11) for this).
- Improvement: Added Support for `+` in roles, to describe `and` relationships between roles e.g. `Admin,Manager` (or) vs `Admin+Manager` (and)

- Fixed: Roles and policies not being applied to individual endpoints when the `API Settings` have the `Default API Security` set to `Secured by default`
 

### Version 5.4.4

- Improvement: Added an `IControllerTemplate` interface for custom dispatch support.

### Version 5.4.3

- Improvement: Will now respect query string parameter names as introduced in [`Intent.Metadata.WebApi` version `4.3.2`](https://github.com/IntentArchitect/Intent.Modules/blob/development/Modules/Intent.Modules.Metadata.WebApi/release-notes.md#version-432).

### Version 5.4.2

- Improvement: Now respects _OpenAPI Settings_ stereotype's _OperationId_ property for customizing the `operationId` for an endpoint, requires at least version `4.3.1` of the `Intent.Metadata.WebApi` module.

### Version 5.4.1

- Improvement: Internal model update for better identifying Controller Templates during Software Factory Execution.

### Version 5.4.0

- Improvement: The heuristic for whether or not to annotate that particular controller methods can return a 404 response has been improved.
- Improvement: One can now specify a Default Route Prefix for API Services.
- Fixed: Controller methods which would return `JsonResponse<T>` incorrectly had a return type of `ActionResult<T>` instead of `ActionResult<JsonResponse<T>>`.

### Version 5.3.2

- Improvement: `ExceptionFilter` will also look out for `UnauthorizedAccessException` exceptions for being thrown and returned as `FORBIDDEN` HTTP result types. 

### Version 5.3.0

- Improvement: Ensure that Swagger will know about HTTP 500 errors returning `ProblemDetails`.

### Version 5.2.1

- Fixed: Ensure that the `IExceptionFilter` doesn't clash with another library's equivalent interface (such as MassTransit).

### Version 5.2.0

- Improvement: FileBuilder metadata updated.
- Improvement: Updated contract to include Api Version information.
- Improvement: Introduced ExceptionFilter to deal with Exceptions that need to translate into an HTTP response.

### Version 5.1.1

- Improvement: Have controllers fully manage using statements by default.

### Version 5.1.0

- Improvement: Service Operations can now have Default values.
- Fixed: When only a minimalist set of modules was installed, `Application.Contract.Dto` was missing as a type source for controllers.

### Version 5.0.5

- Improvement: Updated dependencies and supported client versions to prevent warnings when used with Intent Architect 4.x.

### Version 5.0.4

- Fixed: Security being applied to operations that have the Unsecured stereotype applied.

### Version 5.0.3

- Improvement: Refactored to use `IHttpEndpoint` abstraction available from `Intent.Modelers.Types.ServiceProxies` version 4+.

### Version 5.0.1

- Improvement: Moved interoperability dependencies for Dispatch.MediatR and Dispatch.Services to this module.

### Version 5.0.0

- Improvement: Switched to abstract model type IControllerModel for ControllerTemplate, allowing support for Controllers being created from different sources.
- Fixed: Operations which returned nullable DTOs would generate uncompilable `typeof(SomeDto?)` for controller operation attributes.

### Version 4.0.2

- Fixed: Errors thrown when applying `application/json` to the Return Type Mediatype the Http Settings of an operation.
- Improvement: Adds `[Produces(MediaTypeNames.Application.Json)]` when explicitly specified in the Http Settings.

### Version 4.0.1

- Fixed: Applying unsecured to a service would have no effect, it would need to be applied to individual operations.

### Version 4.0.0

- New Feature: Upgraded Templates to use new Builder Pattern paradigm.

### Version 3.3.14

- Improvement: Add `GetOperationAttributes` to `ControllerDecorator`.

### Version 3.3.13

- Improvement: Add description to module.


### Version 3.3.12

- Improvement: Updated Intent.Metadata.WebApi that will no longer automatically apply HttpSettings stereotypes but will auto add them using event scripts.

### Version 3.3.11

- New Feature: Http Settings' Return Type Mediatype setting will determine if the primitive return type should be wrapped in a JsonResponse object or not.
- Fixed: Controllers will now add usings for enums.

### Version 3.3.10

- Improvement: Decorators can add attributes to controllers.
- Fixed: Controller actions that made use of Http Headers didn't specify header names.
