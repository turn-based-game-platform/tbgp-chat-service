# tbgp-chat-service — AI Agent Instructions

## Project Type
.NET 10 microservice — Clean Architecture / DDD / CQRS.

## Domain Responsibility
P2P 1:1 messaging between players. Manages conversations, messages, and an invite state machine (`Pending → Accepted / Declined / Cancelled / Expired`). Next: group chats with real membership, and the chat `Invite` aggregate replaced by the game lobby. Domain events are published via RabbitMQ using the Outbox pattern (EF Core interceptor → Outbox table → MassTransit RabbitMQ producer).

## Technology Stack
- **Runtime:** .NET 10, C# 14
- **ORM:** EF Core 10.0, Npgsql (PostgreSQL 18; 17 at least — the built-in `C.UTF-8` collation), xmin concurrency
- **Messaging:** MassTransit 8.3, RabbitMQ (Outbox via `MassTransit.EntityFrameworkCore`)
- **CQRS:** MediatR 12.4.1 (commands/queries only, NOT notifications)
- **Validation:** FluentValidation 12.2
- **Logging:** Serilog (structured, English-only messages)
- **Testing:** NUnit 4, FluentAssertions 7, Testcontainers (PostgreSQL, Redis, RabbitMQ — the platform's `ServiceTestContainers` / `TestImages`), `Microsoft.Extensions.Diagnostics.Testing` (`FakeLogger`, for the business lines)

## Forbidden Patterns
- **AutoMapper** — use explicit static `FromEntity()` factory methods
- **MediatR as event bus** — `INotification` must not be used
- **Data Annotations for EF mapping** — use `IEntityTypeConfiguration<T>` exclusively
- **Custom IUnitOfWork** — `DbContext.SaveChangesAsync()` is the unit of work
- **Custom RowVersion** — PostgreSQL's `xmin`, which the platform maps on every aggregate root itself (`PlatformMapping`, with the bound of the audit columns); no configuration repeats it
- **Magic strings** — all identifiers (cache keys, error codes) must be type-safe constants/factories
- **Direct `IPublishEndpoint` in command handlers** — events go through the platform `DomainEventDispatcherInterceptor` → Outbox. Aggregates raise `IDomainEvent`s; `ChatDomainEventMapper` maps them to `IntegrationEvent`s (envelope filled by the interceptor)
- **`IQueryable<T>` from repositories** — return `Task<T?>` or `Task<List<T>>`
- **In-memory DB for tests** — use Testcontainers (real PostgreSQL container)
- **Controllers** — Minimal APIs only, `ControllerBase` forbidden
- **try/catch in endpoints** — centralized `IExceptionHandler` via `Platform.Shared.Web`

## Architectural Rules
- **Clean Architecture layers:** Domain (no ext deps except Kernel) → Application (MediatR + FluentValidation) → Infrastructure (EF Core, repos, RabbitMQ/Outbox) → Api (Minimal APIs, Program.cs DI)
- **DDD Aggregates:** `Conversation` and `Invite` are separate aggregate roots; `Message` is a child of `Conversation`, `InviteStatusHistory` is a child of `Invite`. The database holds each to its row — an invite to its conversation, a history entry to its invite (foreign keys, `RESTRICT`; nothing here is deleted) — `ForeignKeyTests` hold it. State changes only through explicit methods on the aggregate root; no public setters; no anemic models.
- **Message soft-delete:** `Message : ISoftDeletable`; deletion goes through the aggregate root (`Conversation.DeleteMessage(messageId, requesterId, deletedAtUtc)`, sender-only). A global query filter hides deleted messages from player reads; admin monitoring reads them via `IgnoreQueryFilters` (`MessageDto.IsDeleted`). No `MessageDeleted` integration event yet.
- **Invite state machine:** `Pending → Accepted`, `Pending → Declined`, `Pending → Cancelled`, `Pending → Expired`. Transitions are irreversible. Enforced in domain methods, not in application layer. Expiration is lazy (no background worker): `Accept()` rejects an invite past `ExpiresAtUtc`, and `CreateInvite` closes an expired pending one (`Expire(nowUtc)`, its event goes out) and creates the new one in the same transaction. Until something touches it an expired invite stays `Pending`: `expiresAt` is the truth, and "my invites" leaves it out.
- **Find or create:** one conversation per pair and one pending invite per conversation, held by the database — the pair is stored in one order (`Conversation.OrderPair`, smaller id first) under the unique `ix_conversations_pair`; `ix_invites_one_pending` is a partial unique index. `StartConversation` and `CreateInvite` first take a transaction lock (`LockForTransactionAsync`, keys `chat:pair:{first}:{second}` and `chat:invites:{conversationId}`), so the second of two requests waits for the first and finds what it created; the indexes stay the guarantee — `UniqueIndexTests` shows each refusing a duplicate written straight through the context.
- **Lists:** a conversation's messages are a cursor feed by id (a UUIDv7 — the order they were sent), newest first, for players and for admin monitoring (`ChatLists`, `ChatListQueries`, served by `ix_messages_feed` on (`conversation_id`, `id`)). "My invites" is a bounded list, not a feed: active only, newest first, at most 100, served by the partial indexes `ix_invites_pending_inviter` and `ix_invites_pending_invitee`. `/conversations` stays unbounded until the conversation feed of the group-chat release; a player sits on either seat, so their conversations (`ChatListQueries.ConversationsOf`) read both seats' indexes together — `ix_conversations_pair` for the first (its leading column), `ix_conversations_participant_b_id` for the second. The lookup of a pair reads `ix_conversations_pair`, a conversation's pending invite `ix_invites_one_pending`. Every query an index must serve is built in `ChatListQueries`: the repositories run it, and `ChatListTests` checks its plan.
- **Index names:** an index named in the model gets its database name only through `HasDatabaseName`; the list tests check the index by that name, on a table holding a realistic volume and distribution, vacuumed and analyzed (with a few conversations, each a large share of the table, the planner walks the primary key instead).
- **The database:** UTF-8, the built-in `C.UTF-8` collation (platform libs check it before the migrations; another database stops the start). Tests start their containers with `ServiceTestContainers` — the local stack's versions.
- **Settings:** `appsettings.json` holds only the service's behaviour (log levels, the token audience, the console log), and `SettingsTests` keeps it so. The deployment's environment — `ConnectionStrings:Default`, `ConnectionStrings:redis`, `RabbitMQ:Host`, `Auth:Authority`, the Seq sink, what it shows a developer (`Diagnostics:ApiDocument`, `Diagnostics:StackTraces`), `Telemetry:Endpoint` (where its spans and metrics go — none without it) — comes from the environment file (`UsePlatformEnvironmentFile`, the first call after the builder: `/run/secrets/environment.json`, read when it exists, in any environment — a deployment without it stops at the first key it misses, `EnvironmentFileTests`); the local stack gives the same keys as environment variables. The platform libs check them at start — a missing or invalid value stops the start with the key's name, no `localhost` fallback in code; `Auth:Authority` is https, or plain http only when it is local; a Seq sink the configuration names needs an absolute http or https address, and without it the logs go to the console alone. The test host (`UsePlatformTestHost`) sets them itself: the run's database and Redis, the unreachable test broker, a local identity provider address nothing calls.
- **Redis — only a cache:** the conversation participants are cached (immutable; a non-participant still gets a 404 from cached data), read through the platform's `GetOrSetAsync` (a missing conversation is not cached), best effort (`AddPlatformRedisCache`): with Redis down a read goes to the database. The cache policy is tested on the test run's Redis, never on a double.
- **Access:** every route requires a signed-in caller unless it declares `.AllowAnonymous()` (the platform's fallback policy) — only the probes do; every `/admin` route requires `PlatformPolicies.Admin`. `RouteAccessTests` holds both. A route reads its caller with `IUserContext.RequireUserId()` (a token naming no account is a 401).
- **Not found is one answer:** a conversation or an invite that is missing and one that is not the caller's answer the same 404 (`Conversation.NotFound`, `Invite.NotFound`), on reads and writes alike — a stranger accepting, declining or cancelling an invite included (`Invite.IsParticipant`, checked first); a query that can find nothing returns a `Result`, as commands do. `Conversation.NotParticipant` names only an invitee who is not in the caller's conversation.
- **Time:** the domain never reads the clock — a method that needs "now" takes it (`DateTime nowUtc`), and the handlers pass the registered `TimeProvider`'s; the platform's interceptors stamp the audit fields from the same clock. The tests fix it with `FakeTimeProvider`.
- **The shared checks:** `Platform.Shared.Build` is a global package reference — analyzers as errors, the C# style (a file-scoped namespace and braces as errors, `var` and a primary constructor suggested; the restore's settings in `Directory.Packages.props` and `.editorconfig` the platform's text — a restore and an editor read no package, the build checks both), the banned APIs (no `DateTime.UtcNow`, no `Guid.NewGuid` in code), the layers' references; a line that holds Russian on purpose (test data) ends with `gitleaks:allow`.
- **Namespaces = folder hierarchy:** `TurnBasedGame.ChatService.Domain.Entities.Conversation`
- **Primary constructors** everywhere possible
- **UUIDv7 for all PKs:** `GuidV7.NewGuid()` from Kernel, never `Guid.NewGuid()`
- **Exception handling:** centralized `IExceptionHandler` (`Platform.Shared.Web`) maps `ValidationException`→400 and `DomainException`→HTTP status by its `DomainErrorKind` (`NotFound`→404, `Forbidden`→403, `Unauthorized`→401, `Validation`→422, `Conflict`→409), a unique-index violation→409, a transient infrastructure failure (database, Redis, timeout)→503 + `Retry-After`, other→500 — all as RFC 7807 ProblemDetails carrying `errorCode`/`traceId`/`params`. `Result` failures go through the same envelope via `result.ToResponse(http)`. `UsePlatformWeb()` runs first in the pipeline, right after `UsePlatformRequestLogging()`, so a failure anywhere below it answers the same way
- **An endpoint's answer is typed:** a handler returns `result.ToResponse(http)` (`Results<NoContent, ProblemHttpResult>` — a success without a value is 204; `Results<Ok<T>, ProblemHttpResult>` — 200 and the value) or `TypedResults.Ok(...)`, never `IResult` or an anonymous object: a body is a record named for what it is (`StartedConversation`, `CreatedInvite`). Each route declares the refusals of its handler and its domain with their codes (`.ProducesError(StatusCodes.Status404NotFound, DomainErrors.Conversation.NotFoundCode)`, 403, 409 — a write's 409 with `PlatformErrorCodes.ConcurrencyConflict`, an invite a concurrent answer changed); the platform adds 400/401/403/413/415/429/503 by what the route is. Every code of the domain is a constant of `DomainErrors`; that a player talks to or invites themselves the validators refuse (400 under the field), and no handler repeats it. A request record states its fields' bounds for the API document from the domain's constants (`[property: StringLength(Message.MaxBodyLength, MinimumLength = 1)]` — `property:`, or the document does not see it); the validators stay the check. `ApiDocumentTests` holds every answer named, each route's own refusals, the named successes and the bounds
- **The API document** is registered by the process (`AddOpenApi(o => o.UsePlatformDocument(…))`), so the handlers' and the records' XML comments describe it: each handler internal, its `<summary>` the operation's summary — a short phrase, no final period — its `<remarks>` the description and a `<param>` each value of the route, the query and the body; each route named (`WithName(nameof(handler))`) and under the tag of its resource (`Conversations`, `Invites` — described in `Program.cs`); each record of an answer or a request described, members too (a member a comment names is written `<c>`), its members `required`, an enum's values in its type's `<summary>`. It (`/openapi/v1.json`) and the page that reads it (Scalar, `/scalar/v1`, anonymous) are published by `MapPlatformOpenApi()` only where the deployment sets `Diagnostics:ApiDocument`, and an error answer carries its stack only where it sets `Diagnostics:StackTraces` — never by the environment's name; the test host publishes the document
- **Health checks:** `/health` (liveness, no deps) + `/ready` (readiness from the platform registrations: PostgreSQL — hard; Redis, the bus and the outbox — `degraded`, the service stays ready). The image's `HEALTHCHECK` runs the service itself with `--healthcheck` (exec form — the chiseled image has no shell): `Program.cs`'s first statement, `ReadinessProbe.RunIfAskedAsync`, asks the running process's `/ready` on the loopback and exits 0 or 1 without starting — so Docker knows the service is ready, not only started
- **Serilog:** structured events — the console sink of `appsettings.json` (Serilog's own template) and, in a deployment, Seq; a bootstrap logger with `try/catch/finally`; levels only from `Logging:LogLevel` (Serilog writes, it does not filter)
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
| `POST` | `/conversations` | Player (start/get 1:1 conversation, get-or-create; returns `StartedConversation` — `{ conversationId }`) |
| `GET` | `/conversations/{id}/messages?limit=&before=&after=&sort=` | Player (participant; a cursor feed, newest first) |
| `POST` | `/conversations/{id}/messages` | Player |
| `DELETE` | `/conversations/{id}/messages/{messageId}` | Player (sender only — soft-delete) |
| `POST` | `/conversations/{id}/invites` | Player (returns `CreatedInvite` — `{ inviteId }`) |
| `GET` | `/invites/mine` | Player (active only — pending, before the deadline; newest first, at most 100) |
| `GET` | `/invites/{id}` | Player |
| `POST` | `/invites/{id}/accept` | Player |
| `POST` | `/invites/{id}/decline` | Player |
| `POST` | `/invites/{id}/cancel` | Player |
| `GET` | `/admin/conversations/{id}/messages?limit=&before=&after=&sort=` | Admin (`platform.admin` scope; the same feed, soft-deleted included, flagged `isDeleted`) |
| `POST` | `/admin/conversations/{id}/broadcast` | Admin |
| `GET` | `/health` | Public |
| `GET` | `/ready` | Public |
| `GET` | `/version` | Public |
| `GET` | `/openapi/v1.json`, `/scalar/v1` | Public — the API document and the page that reads it, only where the deployment publishes them |

A command that returns nothing — send, delete, broadcast, accept, decline, cancel — answers 204.

## Commits & versioning
- `type(scope): description`, single line, no body, no co-author. Scope = the area in this repo: `domain`, `application`, `infrastructure`, `api`, `messaging`, `caching`, `invite`, `config`, `docker`, `workflows`, `deps`, `release`; a document — `readme`, `claude`, `changelog`.
- **The pull request's checks** (`.github/workflows/pr-pipeline.yml`, on a pull request to `develop` or `main` — the platform's own, one for every process: `process-pr.yml` of the organization's `.github`, called by its commit; the job `checks / build-test-format`, required by the branch's ruleset): restore (the platform's packages read with the run's own token), gitleaks over the pull request's commits (the platform's text rules from the shared checks' package, extending `.gitleaks.toml`; the image pinned by digest), build, the format gate (whitespace, style, analyzers), the tests, and on a pull request to `main` the version its merge would release, as the release checks it (the call names the release's project). The SDK is the one `global.json` names, in CI and in the image too. Every action a workflow calls is pinned by its commit, its version in a comment, which Dependabot moves on (`.github/dependabot.yml`).
- Own SemVer in `<VersionPrefix>` (`Directory.Build.props`) + `CHANGELOG.md`. Every merge to `main` releases the service: `.github/workflows/main-pipeline.yml` — the organization's `process-main.yml`, called by its commit — runs the gate again with a token that only reads, builds the image from the `Dockerfile` (two stages; the run's token for the package feeds is a BuildKit secret), pushes it to GHCR (tags: the version and `sha-<commit>`) with the attestation of its build (`actions/attest`, kept by GitHub — `gh attestation verify oci://<image>@<digest> --owner turn-based-game-platform`) and tags the merge commit `vX.Y.Z` (annotated, naming the image digest), then publishes the version's release page on GitHub (its `CHANGELOG.md` section, the image by digest, the changes since the version before). A version tagged on another commit, one not above the last, one without its changelog section or one whose section before is not the last release (GitHub keeps one pending run of a release and drops the one before it for the next, so a release that never ran is run first) stops it before anything is published — so every merge to `main` carries a new version, a dependency-only change included; a run again on the commit of its own tag finishes a release cut short (only a missing page is made). Merges to `develop` are not tagged; changes gather under `## [Unreleased]`.

## Build & Test Commands
```bash
dotnet build ChatService.sln
dotnet test ChatService.sln
dotnet format ChatService.sln
```