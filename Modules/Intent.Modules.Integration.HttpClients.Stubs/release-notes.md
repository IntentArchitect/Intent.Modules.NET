### Version 1.1.1

- Improvement: Updated NuGet package versions:
  - `Microsoft.Extensions.Configuration.Binder` 11.0.0 → 11.0.1 (net11.0, net10.0); 10.0.15 → 10.0.16 (net9.0, net8.0); 10.0.15 → 11.0.1 (net7.0, net6.0)
  - `Microsoft.Extensions.DependencyInjection.Abstractions` 11.0.0 → 11.0.1 (net11.0, net10.0); 10.0.15 → 10.0.16 (net9.0, net8.0); 10.0.15 → 11.0.1 (net7.0, net6.0)

### Version 1.1.0

- Improvement: Updated NuGet package versions:
  - `Microsoft.Extensions.Configuration.Binder` 10.0.2 → 11.0.0 (net10.0); 10.0.2 → 10.0.15 (net9.0, net8.0, netstandard2.0)
  - `Microsoft.Extensions.DependencyInjection.Abstractions` 10.0.2 → 11.0.0 (net10.0); 10.0.2 → 10.0.15 (net9.0, net8.0, netstandard2.0)

### Version 1.0.0

- New Feature: On install, generates a dedicated `<App>.Infrastructure.Stubs` project (beside `<App>.Infrastructure`, inheriting its .NET settings) to hold the generated stubs.
- New Feature: Generates a `<Service>HttpClientStub` per Integration HttpClient service contract, implementing the contract with a method per endpoint — data-returning methods are scaffolded with safe default values, while `void`/`Task` methods throw `NotImplementedException` as an implement-me placeholder. Method bodies are developer-owned (`Body = Mode.Ignore`) — customisations are preserved across Software Factory runs while the signature stays in sync with the contract.
- New Feature: Endpoints returning `PagedResult<T>` generate a single-item page that reflects the request — `TotalCount`/`PageCount` of `1`, and `PageNumber`/`PageSize` echoed from the query's paging fields — instead of an all-zero result.
- New Feature: Generates a `StubHttpClientConfiguration` with an `AddStubHttpClients` registration that replaces the real HTTP clients with stubs when the per-group or per-service `UseStub` application setting is enabled.
