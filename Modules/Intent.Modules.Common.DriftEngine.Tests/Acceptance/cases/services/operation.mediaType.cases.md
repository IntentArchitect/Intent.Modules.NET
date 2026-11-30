# operation.mediaType

An Operation's `Http Settings` Return Type Mediatype, against the media type its endpoint sends its response as: ASP.NET Core's `[Produces]` on the action, else on its controller (a string or a `MediaTypeNames` constant), and without one the formatter ASP.NET Core picks, `text/plain` for a `string` and JSON for anything else. `operation.mediaType` is `stated: whenSet`, and the stereotype's own `Default` states nothing. Compared ignoring case. h3's `setHeader(event, 'Content-Type', ...)` is read the same way for a Nitro route (NitroServerTests).

## verified-produces

The action says `[Produces(MediaTypeNames.Application.Json)]`, the model's `application/json`.

```json case
{ "phase": "later", "kinds": ["operation.mediaType"], "requirements": ["R2", "R10"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Shop.Api",
        "elements": [
          { "id": "reports", "type": "Service", "name": "ReportsController",
            "stereotypes": { "Http Service Settings": { "Route": "api/reports" } },
            "children": [
              { "id": "get-summary", "type": "Operation", "name": "GetSummary",
                "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "summary", "Return Type Mediatype": "application/json" } },
                "typeRef": { "type": "string" } },
              { "id": "get-text", "type": "Operation", "name": "GetText",
                "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "text", "Return Type Mediatype": "text/plain" } },
                "typeRef": { "type": "string" } },
              { "id": "get-default", "type": "Operation", "name": "GetDefault",
                "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "default", "Return Type Mediatype": "Default" } },
                "typeRef": { "type": "string" } }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Shop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```csharp file src/Shop.Api/Controllers/ReportsController.cs
using System.Net.Mime;
using Microsoft.AspNetCore.Mvc;

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/reports")]
public class ReportsController : ControllerBase
{
    [HttpGet("summary")]
    [Produces(MediaTypeNames.Application.Json)]
    public ActionResult<string> GetSummary() => "{ \"total\": 1 }";

    [HttpGet("text")]
    public ActionResult<string> GetText() => "plain";

    [HttpGet("default")]
    public ActionResult<string> GetDefault() => "default";
}
```

```json expect
{
  "claims": [
    { "kind": "operation.mediaType", "element": "get-summary", "outcome": "verified", "expected": "application/json", "actual": "application/json",
      "at": "src/Shop.Api/Controllers/ReportsController.cs:11" },
    { "kind": "operation.mediaType", "element": "get-text", "outcome": "verified", "expected": "text/plain", "actual": "text/plain" }
  ],
  "findings": [
    { "rule": "claim/operation.mediaType", "count": 0 },
    { "rule": "engine/noVocabulary", "count": 0 }
  ]
}
```

## contradicted

The model says `text/plain` but the action produces JSON.

```json case
{ "phase": "later", "base": "verified-produces", "kinds": ["operation.mediaType"], "requirements": ["R1", "R11"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```csharp file src/Shop.Api/Controllers/ReportsController.cs
using System.Net.Mime;
using Microsoft.AspNetCore.Mvc;

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/reports")]
public class ReportsController : ControllerBase
{
    [HttpGet("summary")]
    [Produces(MediaTypeNames.Application.Json)]
    public ActionResult<string> GetSummary() => "{ \"total\": 1 }";

    [HttpGet("text")]
    [Produces("application/json")]
    public ActionResult<string> GetText() => "plain";

    [HttpGet("default")]
    public ActionResult<string> GetDefault() => "default";
}
```

```json expect
{
  "claims": [
    { "kind": "operation.mediaType", "element": "get-text", "outcome": "contradicted", "expected": "text/plain", "actual": "application/json" }
  ],
  "findings": [
    { "rule": "claim/operation.mediaType", "severity": "error", "subject": "get-text" }
  ]
}
```
