# Context: Intent.Application.Dtos.Pagination

## Purpose
Generates the paging result types (`PagedResult<T>`, `CursorPagedResult<T>`) and their mapping extensions for
Queries and Service Operations that return them. Some templates only generate when some request in the application
returns the type.

## Architectural Decisions
- **Never read a request's return `TypeReference.Element` without first ruling out its own generic parameter**
  (4.2.3).
  - `CursorPagedResult` and `CursorPagedResultMappingExtensions` decide in `CanRunTemplate` whether any Query or
    Operation returns `CursorPagedResult`. That scan runs for every request in the application, so one unloadable
    type reference stops the whole Software Factory run.
  - Intent can't load an element's type reference to its own generic parameter: reading `.Element` on
    `IdentifiedQuery<T, R> : R`, or on an Operation `Echo<T>() : T`, throws "Failed to find type-reference element".
    This was reported to the user for the Intent support team; the client fix is one line in `TryGetGenericType`.
  - `CursorPagingUsage` checks `TypeReference.ElementId` against the element's own `GenericTypes` and skips a match,
    because such a return type is never `CursorPagedResult`. Both templates call it, so the check lives in one place.
  - Rejected: waiting for the client fix alone. Customers on older clients would keep the crash as soon as they model
    a generic Query that returns `R`, even though paging isn't involved.
