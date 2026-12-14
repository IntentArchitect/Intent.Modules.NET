### Version 1.0.7

- Fixed: Generated `GeoJsonSchemaFilter` sets `Examples` for Swashbuckle.AspNetCore 11 and still sets `Example`, so the Point sample stays in the default Swagger document on Swashbuckle 10. The obsolete `Example` assignment is suppressed so a Swashbuckle 11 build does not warn.

### Version 1.0.6

- Fixed: In an application with more than one ASP.NET Core host project, a host that configures Swagger or Serilog but has no GeoJSON schema filter or geometry destructuring policy of its own (because it lacks the `Startup` or `Distribution` output role) caused the Software Factory to throw `More than one instance of template ... was found`, or to reference another host's class and fail to compile. Such a host is now skipped for that registration, with a Software Factory warning explaining how to add it.

### Version 1.0.5

- Fixed: Installing this module into an application with more than one ASP.NET Core host project (e.g. a Web API alongside a Mobile API) caused the Software Factory to throw `More than one instance of template X was found` instead of generating. All host-scoped template lookups (startup configuration, Swagger configuration, Serilog destructuring policy registration, and the GeoJSON Swagger schema filter) are now resolved per host instead of assuming a single one exists.
- Fixed: The generated Serilog destructuring policy's `TryDestructure` did not mark its `out` parameter with `[NotNullWhen(true)]`, so callers saw a nullable-reference warning when using the result under a `true` return.

### Version 1.0.4

- New Feature: Added `MultiPolygon` geometry type, usable on Domain and Service attributes the same way as `Point`.
- Improvement: The generated Serilog destructuring policy now applies to any NetTopologySuite geometry type (not just `Point`), preventing circular-reference logging issues.
- Improvement: The generated Swagger/OpenAPI schema filter now applies the `geojson` format to every geometry type, clears the reflected C# properties from the schema, and adds a description explaining that the `coordinates` shape depends on the geometry type — `Point` keeps its own realistic coordinate example.

### Version 1.0.3

- Fixed: Minimum client version.

### Version 1.0.2

- Improvement: Updated to work with Microsoft.OpenApi (2.4.1 and up) library version.

### Version 1.0.1

- Improvement: Removed automatic installation into VS designer

### Version 1.0.0

- Improvement: Updated module NuGet packages infrastructure.
- New Feature: [NetTopologySuite](https://nettopologysuite.github.io/NetTopologySuite/) introduced to work with geospatial coordinates.
