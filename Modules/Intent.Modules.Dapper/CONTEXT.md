# Context: Intent.Dapper

## Purpose

Generates Dapper implementations of the repositories modelled in the Domain designer, including repository
operations backed by stored procedures.

## Architectural Decisions

- **Stored-procedure calls use the declared parameter names (1.1.1).** `RepositoryOperationHelper` declares a repository
  operation's parameters with their modelled names (the builder `@`-escapes keywords). The `[Stored Procedure]`
  stereotype path in `StoredProcedureInvocationHelper` used `ToCamelCase()` for the call instead, which broke as soon as
  a parameter was modelled in anything other than camelCase. `Intent.Modelers.Domain` 3.14.0's `Parameter Naming
  Convention` lets Pascal Case and Manual names through. It now uses the modelled name, keyword-escaped through
  `Intent.Modules.Common.Templates.CSharp.ReservedWords`. The mapped `Stored Procedure Invocation` path already
  resolved to the modelled names through the mapping manager, so it was left alone. Developer decision: bodies follow
  the declarations. Rejected: normalising declarations to camelCase, which would also need the mapped path changing.
  Verified with the `Dapper.Tests` probe: `CustomerRepository` parameters modelled as `SearchTerm`, and the
  `[Stored Procedure]` operation `DeactivateCustomers`.

## Invariants & Constraints

- **Every expression that refers to a repository operation's parameter must use the declared (modelled) name.** The
  declaration and the stored-procedure call are built in different helpers, so re-casing in one breaks the other.
