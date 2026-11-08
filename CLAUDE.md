# tbgp-chat-service — AI Agent Instructions

## Project Type
.NET 10 microservice — Clean Architecture / DDD / CQRS.

## Domain Responsibility
P2P 1:1 messaging between players. Manages conversations, messages, and an invite state machine (`Pending → Accepted / Declined / Cancelled / Expired`). Next: group chats with real membership, and the chat `Invite` aggregate replaced by the game lobby (design draft `lobby-and-group-chat.en.md`). Domain events are published via RabbitMQ using the Outbox pattern (EF Core interceptor → Outbox table → MassTransit RabbitMQ producer).

## Technology Stack
- **Runtime:** .NET 10, C# 14
- **ORM:** EF Core 10.0, Npgsql (PostgreSQL 16+), xmin concurrency
- **Messaging:** MassTransit 8.3, RabbitMQ (Outbox via `MassTransit.EntityFrameworkCore`)
- **CQRS:** MediatR 12.4.1 (commands/queries only, NOT notifications)
- **Validation:** FluentValidation 12.2
- **Logging:** Serilog (structured, English-only messages)
- **Testing:** NUnit 4, FluentAssertions 7, Testcontainers (PostgreSQL)

## Forbidden Patterns
- **AutoMapper** — use explicit static `FromEntity()` factory methods
- **MediatR as event bus** — `INotification` must not be used
- **Data Annotations for EF mapping** — use `IEntityTypeConfiguration<T>` exclusively
- **Custom IUnitOfWork** — `DbContext.SaveChangesAsync()` is the unit of work
- **Custom RowVersion** — use PostgreSQL `xmin` via `.UseXminAsConcurrencyToken()`
- **Magic strings** — all identifiers (cache keys, error codes) must be type-safe constants/factories
- **Direct `IPublishEndpoint` in command handlers** — events go through the platform `DomainEventDispatcherInterceptor` → Outbox. Aggregates raise `IDomainEvent`s; `ChatDomainEventMapper` maps them to `IntegrationEvent`s (envelope filled by the interceptor)
- **`IQueryable<T>` from repositories** — return `Task<T?>` or `Task<List<T>>`
- **In-memory DB for tests** — use Testcontainers (real PostgreSQL container)
- **Controllers** — Minimal APIs only, `ControllerBase` forbidden
- **try/catch in endpoints** — centralized `IExceptionHandler` via `Platform.Shared.Web`

## Architectural Rules
- **Clean Architecture layers:** Domain (no ext deps except Kernel) → Application (MediatR + FluentValidation) → Infrastructure (EF Core, repos, RabbitMQ/Outbox) → Api (Minimal APIs, Program.cs DI)
- **DDD Aggregates:** `Conversation` and `Invite` are separate aggregate roots; `Message` is a child of `Conversation`, `InviteStatusHistory` is a child of `Invite`. State changes only through explicit methods on the aggregate root; no public setters; no anemic models.
- **Message soft-delete:** `Message : ISoftDeletable`; deletion goes through the aggregate root (`Conversation.DeleteMessage(messageId, requesterId)`, sender-only). A global query filter hides deleted messages from player reads; admin monitoring reads them via `IgnoreQueryFilters` (`MessageDto.IsDeleted`). No `MessageDeleted` integration event yet.
- **Invite state machine:** `Pending → Accepted`, `Pending → Declined`, `Pending → Cancelled`, `Pending → Expired`. Transitions are irreversible. Enforced in domain methods, not in application layer. Expiration is lazy: `Accept()` rejects if `ExpiresAtUtc <= UtcNow` (no background worker).
- **Namespaces = folder hierarchy:** `TurnBasedGame.ChatService.Domain.Entities.Conversation`
- **Primary constructors** everywhere possible
- **UUIDv7 for all PKs:** `GuidV7.NewGuid()` from Kernel, never `Guid.NewGuid()`
- **Exception handling:** centralized `IExceptionHandler` (`Platform.Shared.Web`) maps `ValidationException`→400 and `DomainException`→HTTP status by its `DomainErrorKind` (`NotFound`→404, `Forbidden`→403, `Unauthorized`→401, `Validation`→422, `Conflict`→409), other→500 — all as RFC 7807 ProblemDetails carrying `errorCode`/`traceId`/`params`. `Result` failures go through the same envelope via `result.ToProblem(http)`
- **Health checks:** `/health` (liveness, no deps) + `/ready` (readiness, checks PostgreSQL)
- **Serilog:** `{Timestamp} {Level} {Message} {Properties} {Exception}` format, bootstrap logger with `try/catch/finally`
- **Persistence via `SaveChangesBehavior`:** `SaveChangesAsync()` is called exactly once, at the end of a command, by the platform `SaveChangesBehavior` (registered via `AddPlatformBehaviors()`). Handlers must NOT call `SaveChangesAsync()` themselves. Queries never save. All interceptors (Audit/SoftDelete/DomainEventDispatcher/StateHistory) fire inside that single call.
- **Logging via `LoggingBehavior`:** entry/exit/duration of every Command/Query is logged by the platform `LoggingBehavior`. Handlers log business events only — no technical entry/exit logging in handlers.
- **Explicit logs:** source-generated methods (`[LoggerMessage]`) in `Application/Logging/ChatLog.cs` — an invite created, accepted, declined, cancelled or expired, an admin's broadcast. A line names the invite or the conversation by id; who acted is the request's `UserId`, added to every line by the platform's enricher (so a target parameter is never named `UserId`). No line carries content: a message's text and a broadcast's body never reach the logs.

## Naming Conventions
- Solution: `ChatService.sln`
- Projects: `TurnBasedGame.ChatService.Domain`, `.Application`, `.Infrastructure`, `.Api`
- Tests: `TurnBasedGame.ChatService.Domain.Tests`, `.Infrastructure.Tests`, `.Integration.Tests`
- DB tables/columns: `snake_case` (e.g., `conversations`, `created_at_utc`)
- Endpoints: grouped in `ChatEndpoints.cs` as extension methods on `IEndpointRouteBuilder`

## Endpoints
| Method | Route | Access |
|---|---|---|
| `GET` | `/conversations` | Player |
| `POST` | `/conversations` | Player (start/get 1:1 conversation, get-or-create) |
| `GET` | `/conversations/{id}/messages?limit=&before=&after=&sort=` | Player (participant; a cursor feed, newest first) |
| `POST` | `/conversations/{id}/messages` | Player |
| `DELETE` | `/conversations/{id}/messages/{messageId}` | Player (sender only — soft-delete) |
| `POST` | `/conversations/{id}/invites` | Player (returns `{ inviteId }`) |
| `GET` | `/invites/mine` | Player (active only — pending, before the deadline; newest first, at most 100) |
| `GET` | `/invites/{id}` | Player |
| `POST` | `/invites/{id}/accept` | Player |
| `POST` | `/invites/{id}/decline` | Player |
| `POST` | `/invites/{id}/cancel` | Player |
| `GET` | `/admin/conversations/{id}/messages?limit=&before=&after=&sort=` | Admin (`platform.admin` scope; the same feed, soft-deleted included, flagged `isDeleted`) |
| `POST` | `/admin/conversations/{id}/broadcast` | Admin |
| `GET` | `/health` | Public |
| `GET` | `/ready` | Public |

## Commits & versioning
- `type(scope): description`, single line, no body, no co-author. Scope = the area in this repo: `domain`, `application`, `infrastructure`, `api`, `messaging`, `caching`, `invite`, `deps`, `release`.
- Own SemVer in `<VersionPrefix>` (`Directory.Build.props`) + `CHANGELOG.md` + git tag `vX.Y.Z` when a feature/fix lands; a dependency-only bump goes under `### Dependencies` without a version bump.

## Build & Test Commands
```bash
dotnet build ChatService.sln
dotnet test ChatService.sln
dotnet format ChatService.sln
```