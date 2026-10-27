# Changelog

All notable changes to the Chat Service are documented here.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Dependencies

- Removed the unused `OpenIddict.AspNetCore` / `OpenIddict.EntityFrameworkCore` **6.1.0** version pins from `Directory.Packages.props` — no project ever referenced them (the service validates JWTs locally via `Platform.Shared.Security`); no behavioural change.

## [0.2.1] - 2026-10-27

### Changed

- **One JSON policy for every channel.** The service registers `AddPlatformJson()` in its composition root, so HTTP responses now follow the platform policy too: camelCase (as before), **null fields omitted**, **enums as strings**. Readers stay case-insensitive.

### Dependencies

- Bumped `TurnBasedGame.Contracts` to **1.1.0** (game events gained per-player views and the full outcome; this service consumes none of them — dependency bump only).
- Bumped `Platform.Shared.*` to **1.9.0** (unified platform JSON policy: the message bus and the Redis cache now serialize with the platform defaults — camelCase, enums as strings, nulls omitted; readers still accept the previous form, so in-flight messages and cached entries stay readable).

## [0.2.0] - 2026-10-27

### Changed

- Product integration events now come from the new **`TurnBasedGame.Contracts`** package (moved out of `Platform.Shared.Contracts`); bumped `Platform.Shared.*` to **1.7.0**. Behaviour unchanged; the MassTransit message urn moved to the `TurnBasedGame.Contracts.*` namespace.
- **Typed error contract** (`Platform.Shared.*` **1.8.0**): failures now return RFC 7807 ProblemDetails carrying a machine-readable `errorCode`, structured `params`, and a `traceId` (matching the logs), with the HTTP status derived from the domain error's `DomainErrorKind` in one place; `Result` failures go through the same envelope via `ToProblem`. Semantics sharpened: a non-participant still gets `404` (anti-enumeration), but acting on an invite you are not party to is now `403` (was `409`).

## [0.1.0] - 2026-10-25

Baseline — the functionally-complete, green service at the start of continuous changelog tracking.

### Added

- **P2P 1:1 conversations:** get-or-create (`POST /conversations`), list, with timestamps. `Conversation` aggregate root; `Message` is a child.
- **Messages:** send and list; **sender-only soft-delete** (`DELETE …/messages/{messageId}` via `Conversation.DeleteMessage`, `Message : ISoftDeletable`). A global query filter hides deleted messages from players; admin monitoring reads them (`IgnoreQueryFilters`, flagged `isDeleted`). No `MessageDeleted` event yet.
- **Invite state machine:** `Pending → Accepted / Declined / Cancelled / Expired`, enforced in domain methods; irreversible transitions. Expiration is lazy (checked on `Accept`, `ExpiresAtUtc = created + 5 min`; no background worker). Accepting an invite is what starts a `GameSession` (via the event).
- **Admin:** view any conversation's messages (incl. soft-deleted), broadcast a System message to a conversation; live monitoring via the `admin:monitoring` SignalR group.
- **Messaging (RabbitMQ / Outbox):** produces `MessageSent`, `InviteCreated/Accepted/Declined/Cancelled/Expired`, `SystemBroadcastSent` via the platform `DomainEventDispatcherInterceptor` → Outbox.
- **Platform conventions:** EF Core 10 + Npgsql, `xmin` concurrency, UUIDv7 PKs, `IAuditable`, Serilog, `/health` + `/ready`, centralized `IExceptionHandler`.
