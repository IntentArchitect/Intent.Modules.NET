# Intent.Application.MediatR.FluentValidation

This module provides the logic and templates for creating `Command` and `Query` validators using [FluentValidation](https://fluentvalidation.net/).

## Creating Command/Query Validators

By default, a `validator` is automatically generated for every `Command` and `Query`. This includes cases where the validator would otherwise be empty (unlike the validators for `DTOs`, which are only created when necessary: [see here](https://github.com/IntentArchitect/Intent.Modules.NET/blob/master/Modules/Intent.Modules.Application.FluentValidation.Dtos/docs/README.md#creating-dto-validators)).

This behavior can be controlled using the `Generate Stub Validators` application setting. When enabled (the default), this setting generates a validator for every `Command` and `Query`, even if no validations are specified. If disabled, a `validator` will only be generated if it contains actual validation rules.

![Stub Validators Setting](images/stub-validators.png)

## Generic Commands and Queries

A generic Command or Query (see `Intent.Application.MediatR`) gets a generic validator with the request's generic parameters and constraints, validating the open type:

```csharp
public class IdentifiedCommandValidator<T, R> : AbstractValidator<IdentifiedCommand<T, R>>
    where T : IRequest<R>
{
    ...
}
```

FluentValidation's assembly scan never registers an open generic validator, so on its own it never runs. A closed use's validator includes it, closed over the same type arguments, before its own rules:

```csharp
public ShipOrderIdentifiedCommandValidator(IValidatorProvider provider)
{
    Include(new IdentifiedCommandValidator<ShipOrderCommand, bool>(provider));
    ConfigureValidationRules();
}
```

So sending `ShipOrderIdentifiedCommand` runs the base request's rules (for example `Id` not empty) as well as its own. With `Generate Stub Validators` off, a closed use with no rules of its own still gets a validator when its base has rules. This works with the consolidated single-file setting too.
