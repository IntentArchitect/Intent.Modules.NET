using System;
using System.Collections.Generic;
using System.Linq;
using Intent.Engine;
using Intent.Metadata.Models;
using Intent.Modules.Common;
using Intent.Modules.Common.FileBuilders.MarkdownFileBuilder;
using Intent.Modules.Common.Templates;
using Intent.RoslynWeaver.Attributes;
using Intent.Templates;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.ProjectItemTemplate.Partial", Version = "1.0")]

namespace Intent.Modules.Application.Wolverine.Templates.CommandHandlerSkill
{
    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public class CommandHandlerSkillTemplate : MarkdownBaseTemplate<object>, IMarkdownFileBuilderTemplate
    {
        [IntentManaged(Mode.Fully)]
        public const string TemplateId = "Intent.Application.Wolverine.CommandHandlerSkillTemplate";

        internal const string SkillName = "wolverine-command-handler";

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public CommandHandlerSkillTemplate(IOutputTarget outputTarget, object model = null) : base(TemplateId, outputTarget, model)
        {
            WithContentHashing = true;
            MarkdownFile = new MarkdownFile($"SKILL", relativeLocation: SkillName)
                .FromMarkdown($"""
---
name: {SkillName}
description: Implements business logic in Wolverine command handler Handle methods. MUST load before creating or editing any command handler e.g. *CommandHandler.cs.
template-id: {TemplateId}
---

# Wolverine Command Handler

Fill in the `Handle` method of an existing command handler. Its signature is generated; only the body is yours.

## Rules

- Mark `Handle` with `[IntentManaged(Mode.Fully, Body = Mode.Ignore)]` when you write its body.
- Wolverine handlers are plain classes found by naming convention. Never make one implement a handler interface such as `IRequestHandler`.
- Change only what the task needs. Leave the rest of the file as it is, and keep unrelated refactors out.
- Start by reading the handler, its command, response and validator, the repository interfaces and the domain types it touches, and work out the intended flow from their names and from nearby features.
- Inject only Domain and Application types. No Entity Framework, Dapper, `DbContext`, SQL client or other infrastructure type belongs in a handler.
- Let the domain model drive the code: use its aggregates, value objects, statuses and business terms rather than names of your own.
- Load aggregates through their repository interface and change them through their domain behaviour, not by setting state ad hoc. Put durable business rules on the entity or a domain service when nearby code does that.
- Before changing state, check what nearby handlers check: that the entity exists, and that the caller may act on it (ownership, eligibility, status).
- Look for similar handlers, repository methods and domain operations before writing, and follow the nearest similar handler for result types, error handling and events. Don't invent a new result or exception style where one exists. Publish an event only where nearby code already does.
- Never aggregate in memory (Count, Sum, GroupBy and the like). Call a repository method that returns the result.
- When a repository method is missing: if a designer will use it, for example mapped from a command or query, model it as a repository operation; otherwise add it by hand to the repository interface and the repository. Name it for the domain intent (`GetForUpdateAsync`, `ExistsBy…Async`), not for storage, and keep storage details such as includes, joins and SQL out of the handler.
- Pass the `cancellationToken` to every async call.
- Private helper methods in the handler are fine when they make the flow easier to read.
- Before finishing, review your code against every rule in this skill, the sections below included.

## Invoking a generic Command or Query

When the handler invokes a generic Command or Query (one that declares generic types), or a closed use of one (a Command or Query that inherits a generic one with type arguments):

- Invoke the closed use, such as `ShipOrderIdentifiedCommand`, on the message bus like any request (`InvokeAsync<bool>`). Its constructor takes the inherited fields first, then its own; fill them all.
- Never invoke the generic request itself, even with the type arguments the invocation carries (`IdentifiedCommand<ShipOrderCommand, bool>`). No handler handles it, so the invocation fails at runtime with `IndeterminateRoutesException`. If there is no closed use for those arguments, tell the user one needs modelling.

## Implementing a generic Command and its closed uses

- A generic Command's handler is an abstract base class with a `protected` constructor and a `protected` `Handle`, which Wolverine doesn't discover. Write the logic every closed use shares there.
- Each closed use's handler subclasses it. When you add a dependency to the base handler's constructor, give every closed use's handler a constructor that takes it and passes it on, such as `public ShipOrderIdentifiedCommandHandler(IMessageBus bus) : base(bus)`.
- A closed use's `Handle` starts as `return await base.Handle(request, cancellationToken);`. Use the closed use's own fields before or after that call. Keep it `public`: it is the method Wolverine routes the closed use to.
""");
        }

        [IntentManaged(Mode.Fully)]
        public override IMarkdownFile MarkdownFile { get; }

        [IntentManaged(Mode.Fully)]
        public override ITemplateFileConfig GetTemplateFileConfig() => MarkdownFile.GetConfig();

    }
}
