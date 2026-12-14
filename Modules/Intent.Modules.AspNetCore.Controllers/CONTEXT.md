# Context: Intent.AspNetCore.Controllers

## Purpose
Generates ASP.NET Core MVC controllers from Services designer elements, plus the supporting filters
(`ExceptionFilter`, `BinaryContentFilter`) and JSON response helpers they rely on.

## Architectural Decisions
- **`ExceptionFilter.OnException` is generated with `Body = Mode.Merge`** (since 7.1.16) — users routinely
  need to map their own exception types to HTTP results, and the natural place is another `case` in the
  generated `switch`. Under the class's default `Mode.Fully` any hand-added case was removed on the next
  Software Factory run. Merge keeps user cases while the template (and the extensions below) still own
  and refresh theirs. Rejected: `Body = Mode.Ignore` — that would stop modules installed later (FluentValidation,
  NotFound, ModularMonolith) from ever adding their cases to an existing filter.
- **HTTP `QUERY` gets a generated `HttpQueryAttribute` (since 7.2.0)** — ASP.NET Core 10 ships
  `HttpMethods.Query` but no attribute, so the template mirrors `HttpPostAttribute` as an `HttpMethodAttribute`
  subclass, following the `BinaryContentAttribute` single-file pattern. The controller template already emits
  `[Http{Verb}]`, so `QUERY` needed no change there. The attribute is gated on any operation using `QUERY`
  (`HttpQueryHelper.NeedsHttpQueryInfrastructure`) so apps without one see no diff. It is not gated on .NET 10:
  routing accepts any method name, so on earlier targets the attribute uses `"QUERY"` and its comment drops
  the `HttpMethods.Query` cref (a cref to a missing member is a build warning).
  - **Retire it once ASP.NET Core ships its own.** Checked 2026-11-06: no `HttpQueryAttribute` in
    `Microsoft.AspNetCore.Mvc.Core` up to 10.0.14 or 11.0.0-rc.3 (MVC ships only in the shared framework, so
    there is no NuGet package to raise). Check the newest `Microsoft.AspNetCore.App.Ref` on nuget.org for
    `Microsoft.AspNetCore.Mvc.HttpQueryAttribute`. When it exists, stop generating ours for apps targeting that
    .NET version and up (`GetMaxNetAppVersion`) and let `[HttpQuery]` resolve to the framework's. Generating
    both makes `[HttpQuery]` ambiguous wherever `Microsoft.AspNetCore.Mvc` is imported. Rejected for now:
    `[AcceptVerbs("QUERY")]` — it needs no generated type, but breaks the controller template's uniform
    `[Http{Verb}]` emission for one verb.
- **`QUERY` is GET-like everywhere responses are decided** (`Utils` return switch, `CanReturnNotFound`, the XML
  and `ProducesResponseType` switches): a `QUERY` request is safe and idempotent, only with its criteria in the body.
- **A `GET`/`QUERY` with no return type is annotated 204, not 200 (since 7.2.1).** The runtime already returned
  `NoContent()` (`Utils.GetReturnStatement`), but the `ProducesResponseType` attribute and the `<response>` XML doc
  said 200. Both now default to 204 when `ReturnType` is null, exactly as `PUT`/`PATCH` already did, and the doc
  text reads `Successful request, no content returned.` instead of `Returns the specified .`. A user-set
  `Success Response Code` still wins, because the default still goes through `_responseMapper`. `DELETE` is
  intentionally still 200 (it returns `Ok()`), and `POST` stays 201. Rejected: emitting both 200 and 204 for
  the no-return-type case, which documents a response the action never produces. Needed because the
  `Intent.Metadata.WebApi` validation requiring a return type on `GET`/`QUERY` was removed, so the case is now modellable.
- **`BinaryContentFilter` emits one .NET 8+ body that compiles on Swashbuckle 10 and 11.**
  Microsoft.OpenApi 2.x types `Content` as `IDictionary<string, OpenApiMediaType>`. 3.x types it as
  `IDictionary<string, IOpenApiMediaType>`, and `IOpenApiMediaType` is absent from 2.x, so neither dictionary
  type compiles on both. The filter builds the dictionary from `OpenApiRequestBody.Content`'s property type and
  sets `operation.Parameters ??= []`, because `Parameters` is nullable on both. The filter imports `System`,
  because apps without implicit usings do not see `Activator`. The registry still reports the locked .NET 10
  Swashbuckle 10.2.3 after a project moves to 11, so the shape cannot follow that version.
  Rejected: a 3.x-only dictionary, which fails on 10.x; keeping the registry check, which regenerates the 10.x
  dictionary onto a project that is already on 11.

## Invariants & Constraints
- **The `Body = Mode.Merge` on `OnException` needs RoslynWeaver 5.0.2 or later**, so the module depends on
  `Intent.OutputManager.RoslynWeaver` 5.0.2. Earlier versions merge the `switch` as one statement: a
  hand-added case makes the whole `switch` count as the developer's, and the generated `switch` is added
  again below it. That was reproduced on 5.0.1. 5.0.2 merges a `switch` case by case, so user cases,
  restored generated cases and module-contributed cases all end up in one `switch`. Don't lower this
  dependency while the filter is in Merge mode.
- **The `HttpQueryAttribute` template must add its own `System` usings.** Two test apps
  (FastEndpointsTest, Standard.AspNetCore.TestApplication) have no implicit usings, and that is where a
  missing `AddUsing` shows up; apps with implicit usings hide it.
- The exception `switch` inside `OnException` carries the builder metadata `exception-switch`. Other modules
  find it with `FindMethod("OnException").FindStatement(p => p.HasMetadata("exception-switch"))` and append
  cases. Renaming the method or dropping the metadata silently stops those modules contributing cases.
- **`BinaryContentFilter` emits `operation.RequestBody.Content!.Add(...)`: no `!` on `RequestBody`, but
  `Content!` is kept.** SonarAnalyzer 10.35's S8969 flags a `!` on an expression the compiler already knows
  is non-null, which fails apps that treat warnings as errors. `RequestBody` was just assigned a `new`
  value, so its `!` was removed. `Content!` was kept because `RequestBody` is an interface in OpenApi 2.x,
  so the compiler may not carry the initialiser's `Content` through. Removing it unproven risks a CS8602
  warning instead. No test app with this filter has been built against Sonar 10.35 yet. Drop `Content!`
  only once a build reports it.

## Module Interactions
- **Intent.ModularMonolith.Host** — adds a `ValidationException` case to the exception switch via the
  `exception-switch` metadata (in an `OnBuild` at priority 1000, skipped if a `case ValidationException` already exists).
- **Intent.Bugsnag** — enriches the generated `ExceptionFilter` to report exceptions to Bugsnag.
- **Intent.Metadata.WebApi** — written against 4.8.0-pre.0, the first version with `HttpVerb.Query` and the
  `QUERY` option on the `Http Settings` verb. That is the floor for the HTTP `QUERY` support.
- **Intent.AspNetCore.Swashbuckle / Intent.AspNetCore.Scalar** — describe `QUERY` actions in the OpenAPI
  document on .NET 10 only. This module does not depend on either.
  - The `.imodspec` detect floor for Swashbuckle is 6.1.0-pre.0, its first version with a `QUERY` filter. Below
    it, one `QUERY` action makes the whole Swagger document return 500, at runtime. It is the only `QUERY`
    floor kept (Intent.Metadata.WebApi carries none, see its CONTEXT.md). It lives here because an app needs
    Controllers 7.2.0 before a `QUERY` action generates at all, and because FastEndpoints refuses Swashbuckle 6
    and later, so a floor in Intent.Metadata.WebApi would lift Swashbuckle in FastEndpoints apps too.
