### Version 1.0.6

- Fixed: With `Intent.AspNetCore.DistributedCaching` installed alongside Cosmos DB, DynamoDB, Dapr state, MongoDB, Table Storage or Redis OM, queued distributed cache writes ran before those stores saved. The cache's unit of work is now the outermost one, so it writes only after every data store has saved.
- Fixed: With "Automatically persist unit of work" turned off, the distributed cache's unit of work was opened but never saved, so every cache write made inside it was discarded. Its `SaveChangesAsync` is now always called once the command completes without throwing, so a handler that decides not to save should not queue cache writes either.

### Version 1.0.5

- Added: An `ApplyUnitOfWorkImplementations` overload for consumers with no existing invocation statement to wrap, so a middleware-style consumer can generate just the persistence-save logic.

### Version 1.0.4

- Fixed: `GetUnitOfWorkSettings()` threw a `NullReferenceException` instead of returning `null` when called by another module while `Intent.Common.UnitOfWork` is not installed.

### Version 1.0.3

- Improvement: Updated module documentation to use centralized documentation site.

### Version 1.0.2

- Updated: Module icon

### Version 1.0.1

- Fixed: Reference no longer added to the VS designer

### Version 1.0.0

Initial Release
