### Version 1.0.4

- Fixed: With `Intent.AspNetCore.DistributedCaching` installed alongside Cosmos DB, DynamoDB, Dapr state, MongoDB, Table Storage or Redis OM, queued distributed cache writes ran before those stores saved. The cache's unit of work is now the outermost one, so it writes only after every data store has saved.

### Version 1.0.3

- Improvement: Prevent `CancellationToken` automatically applied with `Asyncronous` stereotype applied with `No Cancellation Token` set to true.

### Version 1.0.2

- Improvement: Updated to use `IMessageBus` instead of `IEventBus` (variable name changed from `eventBus` to `messageBus`). Maintains backward compatibility by supporting both `IEventBus` and `IMessageBus` interfaces.

### Version 1.0.1

- Improvement: Dependency updates.

### Version 1.0.0

- Initial release of Intent.Modules.Aws.Lambda.Functions.Dispatch.Services.