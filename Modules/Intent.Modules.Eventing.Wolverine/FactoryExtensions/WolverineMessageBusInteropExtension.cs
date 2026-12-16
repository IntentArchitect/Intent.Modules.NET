using System.Linq;
using Intent.Engine;
using Intent.Modelers.Services.EventInteractions;
using Intent.Modules.Common;
using Intent.Modules.Common.CSharp.Builder;
using Intent.Modules.Common.CSharp.Templates;
using Intent.Modules.Common.Plugins;
using Intent.Modules.Common.Templates;
using Intent.Modules.Constants;
using Intent.Modules.EntityFrameworkCore.Shared;
using Intent.Modules.Eventing.Contracts;
using Intent.Modules.Eventing.Contracts.Templates;
using Intent.Modules.Eventing.Wolverine.Settings;
using Intent.Modules.Eventing.Wolverine.Templates;
using Intent.Plugins.FactoryExtensions;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.Templates.FactoryExtension", Version = "1.0")]

namespace Intent.Modules.Eventing.Wolverine.FactoryExtensions
{
    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public class WolverineMessageBusInteropExtension : FactoryExtensionBase
    {
        public override string Id => "Intent.Eventing.Wolverine.WolverineMessageBusInteropExtension";

        [IntentManaged(Mode.Ignore)]
        public override int Order => 0;

        protected override void OnAfterMetadataLoad(IApplication application)
        {
            const string WolverineMessageBusId = "d87ae50c-5ac0-4d95-a45c-e6b185b7675a";
            MessageBusRegistry.Register(WolverineMessageBusId, Templates.Constants.BrokerStereotypeIds);
        }

        protected override void OnBeforeTemplateExecution(IApplication application)
        {
            InstallMessageBusForServiceContractDispatch(application);
            InstallMessageBusForWolverineDispatch(application);
            InstallMessageBusForMediatRDispatch(application);
            InstallMessageBusForMediatorDispatch(application);
        }

        protected override void OnAfterTemplateRegistrations(IApplication application)
        {
            InstallMessageBusForDbContextForTransactionalOutboxPattern(application);
        }

        /// <summary>
        /// R6.3: when the Transactional Outbox setting is Durable, the application layer's explicit
        /// `_messageBus.FlushAllAsync(...)` call is stripped out of the dispatch layer (controllers,
        /// the Wolverine handler policy, the MediatR config lambda, the Mediator pipeline item) and replaced with a single splice
        /// into <c>ApplicationDbContext.SaveChanges</c>/<c>SaveChangesAsync</c> instead — see
        /// <see cref="InstallMessageBusForDbContextForTransactionalOutboxPattern"/>. The dispatch-layer
        /// flush is dispatcher-specific and would double-flush (or, without the splice, be discarded
        /// entirely with nothing left to dispatch the buffered messages) if left in place. Mirrors
        /// Intent.Modules.Eventing.MassTransit/FactoryExtensions/MessageBusInteropExtension.cs.
        /// <para>
        /// Also applies when this application registers no <c>IMessageBus</c> at all (a subscribe-only
        /// application, R3.9), whatever the outbox setting. The ServiceContract controller installer injects
        /// the bus whenever the bus interface exists, which Eventing.Contracts always generates, so without
        /// this every controller's constructor depends on a service nothing registers and every request to it
        /// fails with "Unable to resolve service for type '...IMessageBus' while attempting to activate
        /// '...Controller'". There the constructor parameter, its field and its assignment are removed too.
        /// </para>
        /// <para>
        /// The other ASP.NET Core service-contract dispatchers (MVC controllers, gRPC services and FastEndpoints
        /// endpoints) inject and flush the bus the same way, with the same parameter names and the same
        /// "eventbus-flush" tag, so they get the same treatment. Their template ids are string literals: this
        /// module takes no reference on those modules.
        /// </para>
        /// </summary>
        private void InstallMessageBusForServiceContractDispatch(IApplication application)
        {
            var templates = ServiceContractDispatchTemplateIds
                .SelectMany(templateId => application.FindTemplateInstances<ICSharpFileBuilderTemplate>(TemplateDependency.OnTemplate(templateId)));
            foreach (var template in templates)
            {
                template.CSharpFile.AfterBuild(file =>
                {
                    // Evaluated at build time: whether a bus is registered depends on template instances that
                    // are not all registered yet when this extension runs.
                    var busIsRegistered = template.WolverineMessageBusIsRegistered();
                    if (!IsTransactionalOutboxPatternSelected(application) && busIsRegistered)
                    {
                        return;
                    }

                    var priClass = file.Classes.First();
                    foreach (var method in priClass.Methods)
                    {
                        var statementToRemove = method.FindStatement(stmt => stmt.HasMetadata("eventbus-flush"));
                        statementToRemove?.Remove();
                    }

                    if (!busIsRegistered)
                    {
                        RemoveMessageBusDependency(priClass);
                    }
                }, 1000);
            }
        }

        private static readonly string[] ServiceContractDispatchTemplateIds =
        [
            "Intent.AspNetCore.Controllers.Controller",
            "Intent.AspNetCore.Mvc.MvcController",
            "Intent.AspNetCore.Grpc.TraditionalService",
            "Intent.FastEndpoints.EndpointTemplate"
        ];

        /// <summary>
        /// Removes the bus parameter the ServiceContract dispatch installers add, with its field and assignment.
        /// Matched on the parameter name those installers use ("messageBus", or "eventBus" for the legacy
        /// interface) as well as the type, never on the type alone: an endpoint dispatching through Wolverine
        /// injects Wolverine's own <c>IMessageBus</c> (as "sender"), whose short name is the same as the
        /// Contracts interface's. Type names are compared as written rather than resolved, because resolving
        /// one with GetTypeName adds its namespace to the file's usings, which would make that short name
        /// ambiguous.
        /// </summary>
        private static void RemoveMessageBusDependency(CSharpClass @class)
        {
            var ctor = @class.Constructors.FirstOrDefault();
            if (ctor == null)
            {
                return;
            }

            var busParameters = ctor.Parameters
                .Where(p => (p.Name == "messageBus" && IsTypeNamed(p.Type, "IMessageBus")) ||
                            (p.Name == "eventBus" && IsTypeNamed(p.Type, "IEventBus")))
                .ToList();

            foreach (var param in busParameters)
            {
                var fieldName = $"_{param.Name}";
                ctor.Parameters.Remove(param);
                ctor.Statements
                    .Where(stmt => stmt.ToString()!.TrimStart().StartsWith($"{fieldName} = "))
                    .ToList()
                    .ForEach(stmt => stmt.Remove());
                @class.Fields
                    .Where(field => field.Name == fieldName)
                    .ToList()
                    .ForEach(field => @class.Fields.Remove(field));
            }
        }

        private static bool IsTypeNamed(string type, string name)
        {
            return type == name || type.EndsWith($".{name}");
        }

        /// <summary>
        /// Strips <c>MessageBusFlushMiddleware</c> (its <c>AddMiddleware</c> and its <c>AddTransient</c>) from the
        /// Wolverine handler policy under the Durable outbox, and also whenever this application registers no
        /// <c>IMessageBus</c> (R3.9). The policy adds the middleware whenever the bus interface exists, and the
        /// middleware takes the bus as a parameter, so in an application that publishes nothing every command
        /// and query would otherwise fail to resolve it.
        /// </summary>
        private void InstallMessageBusForWolverineDispatch(IApplication application)
        {
            var template = application.FindTemplateInstance<ICSharpFileBuilderTemplate>("Intent.Application.Wolverine.ApplicationHandlerPolicy");
            if (template == null)
            {
                return;
            }

            template.CSharpFile.AfterBuild(file =>
            {
                // Evaluated at build time, as for the other dispatch paths.
                if (!IsTransactionalOutboxPatternSelected(application) && template.WolverineMessageBusIsRegistered())
                {
                    return;
                }

                var priClass = file.Classes.First();
                var method = priClass.FindMethod("Apply");
                var statementsToRemove = method.FindStatements(stmt => stmt.HasMetadata("eventbus-flush")).ToList();
                foreach (var statement in statementsToRemove)
                {
                    statement.Remove();
                }
            }, 1000);
        }

        /// <summary>
        /// When this application registers no <c>IMessageBus</c> (R3.9), removes the
        /// <c>cfg.AddOpenBehavior(typeof(MessageBusPublishBehaviour&lt;,&gt;))</c> registration: that behaviour's
        /// constructor takes the bus, so every <c>ISender.Send</c> would otherwise fail to resolve it. The
        /// statement is matched on its text because Intent.Application.DependencyInjection.MediatR adds it without
        /// metadata. For the same reason the Durable-outbox strip below, which looks for "eventbus-flush"
        /// metadata, finds nothing; it is left as it was so publishing applications' output does not change.
        /// </summary>
        private void InstallMessageBusForMediatRDispatch(IApplication application)
        {
            var template = application.FindTemplateInstance<ICSharpFileBuilderTemplate>("Intent.Application.DependencyInjection.DependencyInjection");
            if (template == null)
            {
                return;
            }

            template.CSharpFile.AfterBuild(file =>
            {
                var priClass = file.Classes.First();
                var method = priClass.FindMethod("AddApplication");
                var mediatrConfigLambda = (CSharpInvocationStatement)method?.FindStatement(stmt => stmt.HasMetadata("mediatr-config"));
                if (mediatrConfigLambda == null)
                {
                    return;
                }

                var mediatorConfig = (CSharpLambdaBlock)mediatrConfigLambda.Statements.FirstOrDefault();
                if (mediatorConfig == null)
                {
                    return;
                }

                if (IsTransactionalOutboxPatternSelected(application))
                {
                    var statementToRemove = mediatorConfig.Statements.FirstOrDefault(stmt => stmt.HasMetadata("eventbus-flush"));
                    statementToRemove?.Remove();
                }

                if (!template.WolverineMessageBusIsRegistered())
                {
                    mediatorConfig.Statements
                        .Where(stmt => stmt.ToString()!.Contains("MessageBusPublishBehaviour<"))
                        .ToList()
                        .ForEach(stmt => stmt.Remove());
                }
            }, 1000);
        }

        /// <summary>
        /// Sibling of the MediatR branch for the Mediator dispatch stack. Mediator's pipeline is a literal
        /// <c>typeof(...)</c> array the source generator reads, so the flush behaviour is removed as an
        /// item from the collection published on the <c>AddMediator</c> invocation, never edited in place.
        /// <para>
        /// Stripped in two cases: under the Durable outbox (the flush moves into <c>SaveChanges</c>), and whenever
        /// this application registers no <c>IMessageBus</c> at all (a subscribe-only application, R3.9).
        /// Eventing.Contracts always generates the bus interface, so without the second strip the flush behaviour
        /// would be added to the pipeline and every <c>ISender.Send</c> would throw at resolve time.
        /// </para>
        /// </summary>
        private void InstallMessageBusForMediatorDispatch(IApplication application)
        {
            var template = application.FindTemplateInstance<ICSharpFileBuilderTemplate>("Intent.Application.Mediator.MediatorConfiguration");
            if (template == null)
            {
                return;
            }

            template.CSharpFile.AfterBuild(file =>
            {
                // Evaluated at build time: whether a bus is registered depends on template instances that
                // are not all registered yet when this extension runs.
                if (!IsTransactionalOutboxPatternSelected(application) && template.WolverineMessageBusIsRegistered())
                {
                    return;
                }

                var addMediatorMethod = file.Classes.First().FindMethod("AddMediatorConfiguration");
                var configInvocation = addMediatorMethod?.FindStatement(stmt => stmt.HasMetadata("mediator-config"));
                if (configInvocation == null || !configInvocation.TryGetMetadata<CSharpCollectionExpression>("mediator-pipeline", out var pipeline))
                {
                    return;
                }

                foreach (var item in pipeline.Statements.Where(stmt => stmt.HasMetadata("eventbus-flush")).ToList())
                {
                    pipeline.Statements.Remove(item);
                }
            }, 1000);
        }

        /// <summary>
        /// R6.3: the dispatch-layer flush strips above leave nothing to dispatch the messages
        /// <c>WolverineMessageBus</c> buffers onto its <c>_pendingActions</c> list — publishing only
        /// ever appends to that list; Wolverine's own outbox/durability policies never see a message
        /// until <c>FlushAllAsync</c> actually runs. Mirrors
        /// Intent.Modules.Eventing.MassTransit/FactoryExtensions/MessageBusInteropExtension.cs:
        /// splice the flush directly into <c>ApplicationDbContext.SaveChanges</c>/<c>SaveChangesAsync</c>
        /// instead, below the domain-event dispatch when one exists, otherwise directly above
        /// <c>base.SaveChanges...</c>. This is dispatcher-agnostic by design — see
        /// Intent.Eventing.Wolverine's CONTEXT.md, D5 carve-out.
        /// <para>
        /// Gated on the application actually publishing something, NOT merely on the outbox being
        /// Durable. <c>WolverineEventingRegistrationExtension.RegisterWolverineMessageBus</c>
        /// deliberately registers no bus for a subscribe-only application (no Wolverine-designated
        /// published messages and no sent Integration Commands), so injecting the bus interface into
        /// the DbContext there produces a constructor dependency nothing can satisfy - the host dies
        /// at startup on DI validation ("Unable to resolve service for type '...IMessageBus' while
        /// attempting to activate 'ApplicationDbContext'"), before a single message is handled. The
        /// guard is semantic, not just defensive: a subscribe-only application has no outgoing
        /// messages buffered on the bus, so there is nothing for a flush to dispatch in the first
        /// place. Note this is a deliberate divergence from
        /// Intent.Modules.Eventing.MassTransit/FactoryExtensions/MessageBusInteropExtension.cs, whose
        /// equivalent splice gates on the outbox setting alone - MassTransit has no subscribe-only
        /// registration skip for that guard to have to match.
        /// </para>
        /// </summary>
        private void InstallMessageBusForDbContextForTransactionalOutboxPattern(IApplication application)
        {
            if (!IsTransactionalOutboxPatternSelected(application))
            {
                return;
            }

            var template = application.FindTemplateInstance<ICSharpFileBuilderTemplate>(TemplateRoles.Infrastructure.Data.DbContext);
            if (template is null)
            {
                return;
            }

            if (!PublishesAnyWolverineMessages(application, template))
            {
                return;
            }

            template.CSharpFile.OnBuild(file =>
            {
                var @class = file.Classes.First();
                var busInterface = template.GetBusInterfaceName();
                var busVariableName = template.GetBusVariableName();
                var busFieldName = $"_{busVariableName}";

                var constructor = @class.Constructors.First();
                if (constructor.Parameters.All(p => p.Type != busInterface))
                {
                    constructor.AddParameter(busInterface, busVariableName, p => p.IntroduceReadonlyField());
                }

                var syncMethod = template.GetSaveChangesMethod();
                var syncStatement = syncMethod.FindStatement(stmt => stmt.GetText("") == "DispatchEventsAsync().GetAwaiter().GetResult();");
                if (syncStatement != null)
                {
                    syncStatement.InsertBelow((CSharpStatement)$"{busFieldName}.FlushAllAsync().GetAwaiter().GetResult();");
                }
                else
                {
                    syncStatement = syncMethod.FindStatement(stmt => stmt.GetText("").Contains("base.SaveChanges"));
                    syncStatement?.InsertAbove($"{busFieldName}.FlushAllAsync().GetAwaiter().GetResult();");
                }

                var asyncMethod = template.GetSaveChangesAsyncMethod();
                var asyncStatement = asyncMethod.FindStatement(stmt => stmt.GetText("") == "await DispatchEventsAsync(cancellationToken);");
                if (asyncStatement != null)
                {
                    asyncStatement.InsertBelow((CSharpStatement)$"await {busFieldName}.FlushAllAsync(cancellationToken);");
                }
                else
                {
                    asyncStatement = asyncMethod.FindStatement(stmt => stmt.GetText("").Contains("base.SaveChanges"));
                    asyncStatement?.InsertAbove($"await {busFieldName}.FlushAllAsync(cancellationToken);");
                }
            }, 10);
        }

        private static bool IsTransactionalOutboxPatternSelected(IApplication application)
        {
            return application.Settings.GetWolverineMessageBusSettings()?.TransactionalOutbox()?.IsDurable() == true;
        }

        /// <summary>
        /// Mirrors the publish-side test <c>WolverineEventingRegistrationExtension.RegisterWolverineMessageBus</c>
        /// uses to decide whether to register the bus at all: an application with no Wolverine-designated
        /// published Message and no Wolverine-designated sent Integration Command is subscribe-only, and gets
        /// no bus registration. Anything that injects the bus interface must agree with that test or it
        /// asks the container for a service that was never registered.
        /// </summary>
        private static bool PublishesAnyWolverineMessages(IApplication application, ICSharpFileBuilderTemplate template)
        {
            var metadataManager = template.ExecutionContext.MetadataManager;

            return metadataManager
                       .GetExplicitlyPublishedMessageModels(application)
                       .FilterMessagesForThisMessageBroker(application, Templates.Constants.BrokerStereotypeIds)
                       .Any()
                   || metadataManager
                       .GetExplicitlySentIntegrationCommandModels(application)
                       .FilterMessagesForThisMessageBroker(application, Templates.Constants.BrokerStereotypeIds)
                       .Any();
        }
    }
}
