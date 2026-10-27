# Chat Service

P2P 1:1 messaging microservice for the Turn-Based Game Platform. Manages conversations, messages, and an invite state machine with RabbitMQ/Outbox integration for reliable event publishing.

## Stack

- **Runtime:** .NET 10, C# 14
- **Database:** PostgreSQL 16+ (EF Core 10.0, Npgsql), xmin concurrency
- **Messaging:** MassTransit 8.3, RabbitMQ (Outbox pattern via EF Core interceptor)
- **Validation:** FluentValidation 12.2
- **CQRS:** MediatR 12.4.1
- **Logging:** Serilog (structured, English-only)
- **Testing:** NUnit 4, FluentAssertions 7, Testcontainers (PostgreSQL)

## Architecture

Clean Architecture / DDD / CQRS — four layers:

| Layer | Project | Responsibility |
|---|---|---|
| **Domain** | `TurnBasedGame.ChatService.Domain` | `Conversation` aggregate, `Message` entity, `Invite` state machine, domain errors, repository interfaces |
| **Application** | `TurnBasedGame.ChatService.Application` | Commands, Queries, DTOs, FluentValidation validators, MediatR pipeline |
| **Infrastructure** | `TurnBasedGame.ChatService.Infrastructure` | EF Core `DbContext`, repository implementations, DB configurations, MassTransit/RabbitMQ producers, Outbox interceptor |
| **Api** | `TurnBasedGame.ChatService.Api` | Minimal API endpoints, Serilog, Swagger, health checks |

## Endpoints

| Method | Route | Access |
|---|---|---|
| `GET` | `/conversations` | Player |
| `POST` | `/conversations` | Player (start/get 1:1 conversation, get-or-create) |
| `GET` | `/conversations/{id}/messages` | Player |
| `POST` | `/conversations/{id}/messages` | Player |
| `DELETE` | `/conversations/{id}/messages/{messageId}` | Player (sender only — soft-delete) |
| `POST` | `/conversations/{id}/invites` | Player (returns `{ inviteId }`) |
| `GET` | `/invites/mine` | Player |
| `GET` | `/invites/{id}` | Player |
| `POST` | `/invites/{id}/accept` | Player |
| `POST` | `/invites/{id}/decline` | Player |
| `POST` | `/invites/{id}/cancel` | Player |
| `GET` | `/admin/conversations/{id}/messages` | Admin (`platform.admin` scope; includes soft-deleted, flagged `isDeleted`) |
| `POST` | `/admin/conversations/{id}/broadcast` | Admin |
| `GET` | `/health` | Public (liveness, no dependencies) |
| `GET` | `/ready` | Public (readiness, checks PostgreSQL) |

## Key Design Decisions

- **Invite state machine:** `Invite` entity with states `Pending → Accepted / Declined / Cancelled / Expired`. State transitions enforced through explicit aggregate root methods; expiry is checked lazily on accept (5-minute TTL, no background worker).
- **Message soft-delete:** a sender can delete their own message (`DELETE …/messages/{messageId}`) via `Conversation.DeleteMessage`; it is soft-deleted (`ISoftDeletable`), hidden from players by a global query filter, and still visible to admin monitoring (flagged `isDeleted`).
- **RabbitMQ/Outbox:** domain events are captured by an EF Core `SaveChangesInterceptor`, serialized into an Outbox table, and published to RabbitMQ via MassTransit — ensuring at-least-once delivery.
- **UUIDv7** for all primary keys via `GuidV7.NewGuid()` from `Platform.Shared.Kernel`.
- **xmin concurrency** on all tables via `.UseXminAsConcurrencyToken()`.
- **`IAuditable`** on all entities — `CreatedAtUtc`/`UpdatedAtUtc` set automatically by `SaveChangesInterceptor`.
- **P2P 1:1 only** today — group chats (with the game lobby replacing the invite) are the next phase.

## Build & Test

```bash
dotnet build ChatService.sln
dotnet test ChatService.sln
```

## License

AGPLv3
