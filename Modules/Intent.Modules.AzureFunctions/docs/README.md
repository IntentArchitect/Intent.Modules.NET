# Intent.AzureFunctions

Azure Functions is a serverless computing service provided by Microsoft Azure that enables developers to build and deploy event-driven, scalable, and cost-effective applications without managing the underlying infrastructure. With Azure Functions, developers can write code in various languages like C#, Python, JavaScript, etc., and trigger its execution in response to events from a wide range of sources, such as HTTP requests, timers, message queues, and more. The service automatically scales to handle increased workloads and charges only for the actual compute resources used during the function execution, making it a flexible and efficient solution for building lightweight microservices, automating tasks, and integrating different services in the cloud.

In the service's designer you can model your services in any of the following ways.

- `Azure Function`.
- `Command`s and `Query`s' (Expose as `Azure Function`)
- `Service`s. (Expose the `Operation`s as `Azure Function`)

## Http Triggers

Configure the Azure Function Stereotype:

- Trigger to be `Http Trigger`.

On the `Http Settings` stereotype you can configure the following :

- Verb, the http Verb for the service end point.
- Route, the http route for the service end point.
- Return Type Mediatype, the content type of the service response.

For more information on Azure Function Http Triggers, refer to the official [docs](https://learn.microsoft.com/en-us/azure/azure-functions/functions-bindings-http-webhook-trigger).

## Cosmos DB Triggers

Configure the Azure Function Stereotype:

- Trigger to be `Cosmos DB Trigger`.

On the `Cosmos DB Trigger` stereotype configure the following :

- Connection, name of the Cosmos DB connection string configured in your app.settings.
- Database name, the name of the Azure Cosmos DB database with the container being monitored.
- Container name, the name of the container being monitored.
- LeaseContainerName, the name of the container used to store leases.
- CreateLeaseContainerIfNotExists, when set to true, the leases container is automatically created when it doesn't already exist. The default value is false. When using Azure AD identities if you set the value to true, creating containers is not an allowed operation and your Function won't be able to start.

![Configured Cosmos DB Trigger](images/cosmosdb-trigger-service.png)

Your generated Azure Function will look similar to this:-

```csharp
[Function("CustomersCreated")]
public async Task Run(
    [CosmosDBTrigger(
        databaseName: "CosmosDBTriggerTest", 
        containerName: "Customers", 
        Connection = "RepositoryOptions:CosmosConnectionString", 
        CreateLeaseContainerIfNotExists = true, 
        LeaseContainerName = "leases")] IReadOnlyCollection<CustomerCreatedDto> rawCollection,
    CancellationToken cancellationToken)
{
    if (rawCollection == null || rawCollection.Count == 0) return;
    var customers = rawCollection.ToList();
    await _appService.CustomersCreated(customers, cancellationToken);
}
```

> [!NOTE]
> If you model a `Command` or a `Service` which accepts a non-collection argument, the dispatching will be batched as per the example below.

```csharp
[Function("CustomersCreated")]
public async Task Run(
    [CosmosDBTrigger(
        databaseName: "CosmosDBTriggerTest", 
        containerName: "Customers", 
        Connection = "RepositoryOptions:CosmosConnectionString", 
        CreateLeaseContainerIfNotExists = true, 
        LeaseContainerName = "leases")] IReadOnlyCollection<CustomerCreatedDto> rawCollection,
            CancellationToken cancellationToken)
{
    if (rawCollection == null || rawCollection.Count == 0) return;

    foreach (var customer in rawCollection)
    {
        await _mediator.Send(customer, cancellationToken);
    }
}
```

For more information on Azure Function Cosmos DB Triggers, refer to the official [docs](https://learn.microsoft.com/en-us/azure/azure-functions/functions-bindings-cosmosdb-v2-trigger).

## Timer Triggers

Configure the Azure Function Stereotype:

- Trigger to be `Timer Trigger`.
- Schedule Expression, the NCRONTAB expressions for the timer interval.

For more information on Azure Function Timer Triggers, refer to the official [docs](https://learn.microsoft.com/en-us/azure/azure-functions/functions-bindings-timer).

## Queue Triggers

Configure the Azure Function Stereotype:

- Trigger to be `Queue Trigger`.
- Queue Name, the name of the queue consume.
- Connection, name of the Azure Queue Storage connection string configured in your app.settings.

![Queue Trigger Command](images/queue-trigger-default.png)

Producing an azure function as follows:

```csharp
[Function("CreateCustomer")]
public async Task Run(
    [QueueTrigger("my-queue", Connection = "myconnection")] CreateCustomerCommand createCustomerCommand,
    CancellationToken cancellationToken)
{
    await _mediator.Send(createCustomerCommand, cancellationToken);
}
```

If you want to gain access to the underlying raw queue message check the `Include Message Envelope`, which will give you access the `QueueMessage` version of the message.

Producing an azure function as follows:

```csharp
[Function("CreateCustomer")]
public async Task Run(
    [QueueTrigger("my-queue", Connection = "myconnection")] QueueMessage message,
    CancellationToken cancellationToken)
{
    var createCustomerCommand = JsonConvert.DeserializeObject<CreateCustomerCommand>(message.Body.ToString())!;
    await _mediator.Send(createCustomerCommand, cancellationToken);
}
```

If you configure your `Queue Trigger` Azure function with a result, an additional stereotype will be added to the service `Queue Output Binding`. This stereotype allows you to configure which queue you would like the result of the service to be written to.

![Queue Trigger Response](images/queue-trigger-response.png)

Producing an azure function as follows:

### For InProcess functions:

```csharp
[FunctionName("CreateCustomer")]
public async Task Run(
    [QueueTrigger("my-queue", Connection = "myconnection")] QueueMessage message,
    [Queue("out-queue")] QueueClient queueClient,
    CancellationToken cancellationToken)
{
    var createCustomerCommand = JsonConvert.DeserializeObject<CreateCustomerCommand>(message.Body.ToString())!;
    var result = await _mediator.Send(createCustomerCommand, cancellationToken);
    await queueClient.SendMessageAsync(JsonConvert.SerializeObject(result), cancellationToken);
}
```

### For Isolated functions:

```csharp
[Function("CreateCustomer")]
[QueueOutput("out-queue")]
public async Task<CustomerDto> Run(
    [QueueTrigger("my-queue", Connection = "myconnection")] QueueMessage message,
    CancellationToken cancellationToken)
{
    var createCustomerCommand = JsonConvert.DeserializeObject<CreateCustomerCommand>(message.Body.ToString())!;
    var result = await _mediator.Send(createCustomerCommand, cancellationToken);
    return result;
}
```

## Service Bus Triggers

Configure the Azure Function Stereotype:

- Trigger to be `Service Bus Trigger`.
- Queue Name, the name of the queue to consume, or the name of the topic when a Subscription Name is set. Defaults to the name of the message type when left blank.
- Subscription Name (optional), the topic subscription to consume. Leave blank to consume from a queue.
- Connection, name of the app setting holding the Azure Service Bus connection string. When left blank, Azure Functions uses its default `AzureWebJobsServiceBus` setting.

Without a Subscription Name, an Azure Function consuming from a queue is produced:

```csharp
[Function("CreateCustomer")]
public async Task Run(
    [ServiceBusTrigger("my-queue", Connection = "AzureServiceBus:ConnectionString")] CreateCustomerCommand createCustomerCommand,
    CancellationToken cancellationToken)
{
    await _mediator.Send(createCustomerCommand, cancellationToken);
}
```

With a Subscription Name, an Azure Function consuming from a topic subscription is produced:

```csharp
[Function("CreateCustomer")]
public async Task Run(
    [ServiceBusTrigger("my-topic", "my-subscription", Connection = "AzureServiceBus:ConnectionString")] CreateCustomerCommand createCustomerCommand,
    CancellationToken cancellationToken)
{
    await _mediator.Send(createCustomerCommand, cancellationToken);
}
```

By default, Queue Name and Subscription Name are emitted as-is. To resolve an individual value from configuration, enter an app setting reference such as `%MyApp:OrdersSubscription%`, which Azure Functions resolves at startup.

## Resolving Trigger Names From App Settings

By default, trigger values such as queue names and schedules are written into the generated attributes as-is. To resolve an individual value from configuration, enter an app setting reference such as `%MyApp:OrdersQueue%` in the designer, which Azure Functions resolves at startup.

To do this for every function, enable the `Trigger Names From App Settings` setting (Application Settings > Azure Functions Settings). Each value is then emitted as a reference to a per-function app setting, and `local.settings.json` is seeded with the modelled value:

```csharp
[Function("Orders_ProcessOrder")]
public async Task Run(
    [ServiceBusTrigger("%AzureFunctions:Orders_ProcessOrder:Topic%", "%AzureFunctions:Orders_ProcessOrder:Subscription%", Connection = "AzureServiceBus:ConnectionString")] ProcessOrderCommand processOrderCommand,
    CancellationToken cancellationToken)
```

```json
"AzureFunctions:Orders_ProcessOrder:Topic": "orders",
"AzureFunctions:Orders_ProcessOrder:Subscription": "order-processor"
```

Keys follow `AzureFunctions:{FunctionName}:{Part}`, where `{FunctionName}` matches the `[Function]` name:

| Trigger     | Value                                                          | `{Part}`                 |
| ----------- | -------------------------------------------------------------- | ------------------------ |
| Service Bus | Queue Name (or the topic name when a Subscription Name is set) | `Queue` / `Topic`        |
| Service Bus | Subscription Name                                              | `Subscription`           |
| Queue       | Queue Name                                                     | `Queue`                  |
| RabbitMQ    | Queue Name                                                     | `Queue`                  |
| EventHub    | EventHub Name                                                  | `EventHub`               |
| Cosmos DB   | Database Name, Container Name                                  | `Database` / `Container` |
| Timer       | Schedule Expression                                            | `Schedule`               |

Values you already entered as `%...%` references are left untouched and not seeded. Cosmos DB lease settings (lease database, container and prefix) remain as entered. Connection properties are already app setting names; when one is set, an entry for it is also added to `local.settings.json`.

> **Note:** `local.settings.json` is only used for local development. A deployed Function App must define these settings in its application configuration (in Azure, replace `:` with `__` in the setting name, e.g. `AzureFunctions__Orders_ProcessOrder__Topic`), otherwise the trigger cannot bind and the function will not start.

## Related Modules

### Intent.AzureFunctions.OpenApi

This module introduces Swagger generation and Swagger UI support for Http Trigger functions.

## Application Insights

For Isolated functions, the generated `Program.cs` registers Application Insights with `AddApplicationInsightsTelemetryWorkerService()` and `ConfigureFunctionsApplicationInsights()`, and the module installs `Microsoft.ApplicationInsights.WorkerService` and `Microsoft.Azure.Functions.Worker.ApplicationInsights` into the API project.

This is controlled by the **Use Application Insights** setting under **Azure Functions Settings**, which is on by default. In-process functions are not affected by it.

**On** — `Microsoft.ApplicationInsights.WorkerService` is kept at 2.23.0, the last 2.x release, for every target framework. `Microsoft.Azure.Functions.Worker.ApplicationInsights` only works with the 2.x Application Insights SDK: with `Microsoft.ApplicationInsights.WorkerService` 3.x the app builds but fails at startup with a `TypeLoadException` for `ITelemetryInitializer`, and Microsoft does not plan to make the Functions package compatible with 3.x ([azure-functions-dotnet-worker#3322](https://github.com/Azure/azure-functions-dotnet-worker/issues/3322)). If the API project references a 3.x version, the Software Factory changes it back to 2.23.0, which also repairs apps that picked up 3.x from module versions 5.0.25 to 5.1.0. It leaves the reference alone in two cases:

- The reference is marked `IntentIgnore="true"`. You have taken ownership of it, and a 3.x version will fail at startup.
- The project uses Central Package Management, where the version lives in `Directory.Packages.props`. Change it there by hand.

**Off** — for example when the app uses OpenTelemetry or another monitoring tool. The Application Insights registration and its logging filter are no longer generated, `Microsoft.Azure.Functions.Worker.ApplicationInsights` is removed from the API project, and `Microsoft.ApplicationInsights.WorkerService` is installed at its current 3.x version on .NET 8 and later, for telemetry you configure yourself.

## Local Development

You can use the follow tools to work and test locally for things like QueueStorage **[Azurite](https://learn.microsoft.com/en-us/azure/storage/common/storage-use-azurite?tabs=visual-studio)**, this is a Azure storage emulator. This is installed and running by default if you are using Visual Studio 2022+. **[MS Azure Storage Explorer](https://azure.microsoft.com/en-us/products/storage/storage-explorer/)**, this tool allows you to browse and interact with Azurite.

## Migrating from In-Process functions

To migrate your Azure Functions applications from the .NET 6 In-Process model to Isolated Processes, follow these steps using Intent Architect:

1. **Open Intent Architect**: Launch Intent Architect with your existing Azure Functions application.
2. **Manage Modules**: Right-click on your application in the solution explorer and select **Manage Modules**.
3. **Update Modules**: Ensure that the `Intent.AzureFunctions` modules are updated to the latest versions available.
4. **Open Visual Studio Designer**: Access the Visual Studio designer for that same application.
5. **Select API Host Project**: Find the API host project in the solution. Click on it to highlight it.
6. **Change .NET Version**: Update the .NET version from 6 to 8 (or higher, if applicable) for the API host project.
7. **Change the Output Type**: In the Output Type, select `Console` to make the application an EXE.
8. **Upgrade C# Projects**: Confirm that all other C# projects in the solution are also upgraded from .NET 6 to .NET 8.
9. **Run the Software Factory**: Execute the Software Factory process. As a result, your `Startup.cs` file will be removed, and a new `Program.cs` will be created. Additionally, all Azure Functions within your project will be updated to align with the Isolated Process model.

## How-to topics

### How to use `Newtonsoft.Json` instead of `System.Text.Json` for `HttpTriggers`

The `Http Trigger` Functions will be using the `AzureFunctionHelper` class to delegate the responsibility of deserializing the HTTP Payload to an incoming DTO. To configure your Azure Functions to use `Newtonsoft.Json` follow these steps:

1. Add the following package references to your `API` project:
   ```xml
   <ItemGroup>
       <PackageReference Include="Microsoft.ApplicationInsights.WorkerService" Version="2.23.0" />
       <PackageReference Include="Microsoft.AspNetCore.Mvc.NewtonsoftJson" Version="3.0.0" />
   </ItemGroup>
   ```
2. Inside the `AzureFunctionHelper` class replace the `SerializationSettings` and `DeserializeJsonContentAsync` members:
   ```c#
   [IntentIgnore]
   private static readonly Newtonsoft.Json.JsonSerializerSettings SerializationSettings = new() { ContractResolver = new Newtonsoft.Json.Serialization.CamelCasePropertyNamesContractResolver() };

   [IntentIgnore]
   public static async Task<T> DeserializeJsonContentAsync<T>(Stream jsonContentStream, CancellationToken cancellationToken)
   {
       var requestBody = await new StreamReader(jsonContentStream).ReadToEndAsync(cancellationToken);

       return Newtonsoft.Json.JsonConvert.DeserializeObject<T>(requestBody) ?? throw new FormatException("Unable to deserialize JSON content.");
   }
   ```
3. Update the `ConfigureFunctionsWebApplication` in your `Program.cs` file to configure the outbound JSON serialization:
   ```c#
   var host = new HostBuilder()
    .ConfigureFunctionsWebApplication((ctx, builder) =>
    {
        //IntentIgnore
        builder.Services.AddControllers()
            .AddNewtonsoftJson(options =>
            {
                options.SerializerSettings.ContractResolver = new CamelCasePropertyNamesContractResolver();
            });
    })
    ...
   ```