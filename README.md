<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset=".github/assets/mark-dark.svg">
    <img alt="" src=".github/assets/mark-light.svg" width="96" height="96">
  </picture>
</p>

# Chat Service

P2P 1:1 messaging microservice for the Turn-Based Game Platform. Manages conversations, messages, and an invite state machine with RabbitMQ/Outbox integration for reliable event publishing.

## Stack

- **Runtime:** .NET 10, C# 14
- **Database:** PostgreSQL 18; 17 at least — the built-in `C.UTF-8` collation (EF Core 10.0, Npgsql), xmin concurrency
- **Messaging:** MassTransit 8.3, RabbitMQ (Outbox pattern via EF Core interceptor)
- **Validation:** FluentValidation 12.2
- **CQRS:** MediatR 12.4.1
- **Logging:** Serilog (structured, English-only)
- **Testing:** NUnit 4, FluentAssertions 7, Testcontainers (PostgreSQL, Redis, RabbitMQ — the platform's `ServiceTestContainers` / `TestImages`)

## Architecture

Clean Architecture / DDD / CQRS — four layers:

| Layer | Project | Responsibility |
|---|---|---|
| **Domain** | `TurnBasedGame.ChatService.Domain` | `Conversation` aggregate, `Message` entity, `Invite` state machine, domain errors, repository interfaces |
| **Application** | `TurnBasedGame.ChatService.Application` | Commands, Queries, DTOs, FluentValidation validators, MediatR pipeline |
| **Infrastructure** | `TurnBasedGame.ChatService.Infrastructure` | EF Core `DbContext`, repository implementations, DB configurations, the mapping of domain events to integration events (the platform's interceptor writes them to the outbox) |
| **Api** | `TurnBasedGame.ChatService.Api` | Minimal API endpoints with typed answers, Serilog, the OpenAPI document, health checks |

## Settings

`appsettings.json` holds only the service's behaviour — the log levels, the token audience, the console log — and is the same everywhere. A deployment's environment comes from its environment file, `/run/secrets/environment.json`, a JSON file shaped like `appsettings.json` and read over it when it exists, in any environment; the local stack gives the same keys as environment variables. A missing or invalid value stops the start, naming the key — a deployment without its environment file stops at the first one.

| Key | What |
|---|---|
| `ConnectionStrings:Default` | The service's PostgreSQL database |
| `ConnectionStrings:redis` | Redis — the cache of the conversation participants |
| `RabbitMQ:Host` | The broker: a host name, or an AMQP address with its credentials |
| `Auth:Authority` | The identity provider: https, or plain http only when it is local |
| `Serilog:WriteTo:Seq:Name`, `Serilog:WriteTo:Seq:Args:serverUrl` | The Seq sink (`Seq`) and its address, an absolute http or https one — optional: without the sink the logs go to the console alone |
| `ForwardedHeaders:KnownNetworks`, `ForwardedHeaders:KnownProxies` | The edge proxies whose `X-Forwarded-*` headers are trusted — optional, none by default |
| `Diagnostics:ApiDocument` | `true` publishes the API document (`/openapi/v1.json`) and the page that reads it (`/scalar/v1`, Scalar — nothing sent outward), anonymous; off without the key |
| `Diagnostics:StackTraces` | `true` puts an exception's stack into its error answer — a developer's setting; off without the key |
| `Telemetry:Endpoint` | The OpenTelemetry receiver's base address (OTLP over HTTP — Seq's is `http://<seq>/ingest/otlp`): the service's spans and metrics go there; nothing is shipped without it |

## Endpoints

| Method | Route | Access |
|---|---|---|
| `GET` | `/conversations` | Player |
| `POST` | `/conversations` | Player (start/get 1:1 conversation, get-or-create; returns `{ conversationId }`) |
| `GET` | `/conversations/{id}/messages?limit=&before=&after=&sort=` | Player (a cursor feed, newest first) |
| `POST` | `/conversations/{id}/messages` | Player |
| `DELETE` | `/conversations/{id}/messages/{messageId}` | Player (sender only — soft-delete) |
| `POST` | `/conversations/{id}/invites` | Player (returns `{ inviteId }`) |
| `GET` | `/invites/mine` | Player (active only, the newest first, at most 100) |
| `GET` | `/invites/{id}` | Player |
| `POST` | `/invites/{id}/accept` | Player |
| `POST` | `/invites/{id}/decline` | Player |
| `POST` | `/invites/{id}/cancel` | Player |
| `GET` | `/admin/conversations/{id}/messages?limit=&before=&after=&sort=` | Admin (`platform.admin` scope; the same feed, soft-deleted included, flagged `isDeleted`) |
| `POST` | `/admin/conversations/{id}/broadcast` | Admin |
| `GET` | `/health` | Public (liveness, no dependencies) |
| `GET` | `/ready` | Public (readiness: PostgreSQL; Redis, the bus and the outbox only degrade it) |
| `GET` | `/version` | Public (build metadata) |

A command that returns nothing — send, delete, broadcast, accept, decline, cancel — answers 204. Every answer is typed in
the API document (`/openapi/v1.json`, where the deployment publishes it): the success's body and each refusal, every
error the platform's problem (`errorCode`, `traceId`, `params`).

## Key Design Decisions

- **Invite state machine:** `Invite` entity with states `Pending → Accepted / Declined / Cancelled / Expired`. State transitions enforced through explicit aggregate root methods; expiry is lazy (5-minute TTL, no background worker): `accept` refuses an expired invite, and a new invite closes an expired pending one.
- **Find or create:** one conversation per pair and one pending invite per conversation, held by unique indexes; a transaction lock makes the second of two requests wait for the first.
- **Message soft-delete:** a sender can delete their own message (`DELETE …/messages/{messageId}`) via `Conversation.DeleteMessage`; it is soft-deleted (`ISoftDeletable`), hidden from players by a global query filter, and still visible to admin monitoring (flagged `isDeleted`).
- **RabbitMQ/Outbox:** domain events are captured by an EF Core `SaveChangesInterceptor`, serialized into an Outbox table, and published to RabbitMQ via MassTransit — ensuring at-least-once delivery.
- **UUIDv7** for all primary keys via `GuidV7.NewGuid()` from `Platform.Shared.Kernel`.
- **xmin concurrency** as the concurrency token of every aggregate.
- **`IAuditable`** on the aggregates — `CreatedAtUtc`/`UpdatedAtUtc` stamped by the platform's interceptor from the service's clock.
- **P2P 1:1 only** today — group chats come in release 0.6.0, the game lobby replacing the invite in 0.7.0.

## Build & Test

Restoring takes the platform's packages from GitHub Packages, which asks for a token even for a public package — a
classic one with `read:packages`: [how to give it](https://github.com/turn-based-game-platform/tbgp-deploy#build-a-service-from-source).
The tests start their own containers: Docker must run.

```bash
dotnet build ChatService.sln
dotnet test ChatService.sln
```

A service runs within the whole platform: [the platform host](https://github.com/turn-based-game-platform/tbgp-platform-host)
starts every one with its environment on .NET Aspire, and [the release](https://github.com/turn-based-game-platform/tbgp-deploy#run-it-locally)
runs them from their images.

## License

AGPLv3
