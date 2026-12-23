# Changelog

All notable changes to the Chat Service are documented here.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [0.8.2] - 2026-12-23

### Changed

- CI: the pull request's checks and the release on a merge to `main` are the platform's own, one for every process —
  the organization's `.github`, called by its commit.
- CI: on the shared pipelines **2.0.0** — a pull request to `main` checks the version its merge would release; a
  release runs its gate with a token that only reads, stops on a version tagged on another commit, one not above the
  last or one whose release before never ran, and on a run again of its own commit finishes one cut short (only a
  missing page is made).

### Security

- **The workflows call every action by its commit**, not by a tag its author could move to other code, its version in
  a comment; Dependabot proposes the next one by a pull request (`.github/dependabot.yml`).
- **No long-lived token in the pipelines:** the platform's packages are read with the run's own token, not a personal
  access token kept as a secret.
- **The image carries the attestation of its build** (`actions/attest`, a provenance the release signs with the run's
  own identity, kept by GitHub): that the image is this workflow's build of this commit —
  `gh attestation verify oci://<the image>@<its digest> --owner turn-based-game-platform`.

### Dependencies

- **Platform.Shared 1.41.0** (breaking), past 1.39.2: the C# style comes with the shared checks — a namespace
  file-scoped and every statement's body in braces are errors, `var` and a primary constructor are suggested — where
  `.editorconfig` held it so far; a vulnerable package, transitive ones too, fails the restore — its settings are in
  `Directory.Packages.props`, as a restore reads none of a package's — and the shared checks hold them and
  `.editorconfig` to the platform's text. The code is the same.
- The build image `sdk:10.0.405-resolute` at the digest it was rebuilt under: the same SDK, the base system's updates.

## [0.8.1] - 2026-12-19

### Security

- **On the .NET security servicing release 10.0.16** (from 10.0.15; CVE-2026-128145, a denial of service): the
  platform's libraries 1.39.2, the .NET packages and the EF tool 10.0.16, the SDK 10.0.405, the runtime image
  `aspnet:10.0.16`, by digest.

### Changed

- **The image holds its own platform's files alone:** restored and published for the platform it is built for
  (`-a $TARGETARCH`), so a package's native files for any other platform stay out.
- The pull request's checks run with a token that reads the repository and nothing else.

## [0.8.0] - 2026-12-08

### Changed

- **An invite's answer names its status's type:** `status` is the service's own enumeration in the API document,
  where it was a string — a client's generated type lists its values; every member of a conversation, a message and an
  invite is required, as the service always writes it (a null where there is no value). The JSON is the same.

### Dependencies

- **Platform.Shared 1.39.1** (1.39.0 breaking), past 1.38.1: the service's spans and metrics go to the receiver its
  environment names (`Telemetry:Endpoint`) — a request a trace of its steps: its outgoing calls, its database commands,
  the messages it sends and consumes; a probe and a background poll none — and its metrics: the runtime's, the
  requests', the database's, the bus's. Its own reference to OpenTelemetry's hosting package goes: the libraries bring
  it. A client gone while the service answers it with an error is a closed request (499), no longer two Errors and a
  request line "responded 500".
- **TurnBasedGame.Contracts 1.4.0**, past 1.3.0: every event described; the events are the same.
- **Platform.Shared 1.38.1** (1.37.0 breaking), past 1.36.0: the API document says what every route is and does — each
  operation named (`StartConversation`, `AcceptInvite`, …) and described from the service's own comments, under the tag
  of its resource (`Conversations`, `Invites`); each value of a route, a query and a body described, the lists' bounds
  stated; every record described, member by member, an invite's status with its values; each refusal naming its codes —
  the domain's (`Conversation.NotFound`, `Invite.NotPending`, …) and the platform's concurrent change
  (`General.ConcurrencyConflict`); who may call each — in the platform's one form, which its test holds. Its page is
  Scalar at `/scalar/v1`, sending nothing outward, where it was Swagger UI at `/swagger`; a readiness check's status is
  the platform's type — what `/ready` writes is the same.
- **Platform.Shared 1.36.0**, past 1.35.0: the keys the service makes sort in the order it made them, within one
  millisecond too, so a conversation's messages sent within one keep the order they were sent in its feed; a database
  failure no longer writes EF Core's own lines at Error — the host's line of the failure, with its stack, is the one;
  the HTTP client factory writes from Warning, so fetching the identity provider's signing keys no longer leaves its
  lines at Information.

## [0.7.0] - 2026-12-02

### Changed

- **A command that returns nothing answers 204 No Content** (`Platform.Shared.*` **1.34.0**): sending a message, an
  admin's broadcast, accepting, declining and cancelling an invite answered 200 with no body; deleting a message already
  answered 204.
- **The API document names every answer of every route**, so a client's types come from it whole: the success's type —
  starting a conversation answers `StartedConversation` and creating an invite `CreatedInvite`, the same bodies
  (`{ conversationId }`, `{ inviteId }`) as types of their own — each refusal the route's domain gives (404, 403, 409)
  and those the platform gives by what the route is (400, 401, 403, 413, 415, 503), every error the platform's problem. A
  message's and a broadcast's body carry their bounds in the schema (1 to 2000 characters); the validators stay the
  check.
- **The API document and an error's stack are the deployment's to show** (`Platform.Shared.*` **1.34.0**):
  `/openapi/v1.json` and the page that reads it are published where `Diagnostics:ApiDocument` is set, and an error answer
  carries its exception's stack where `Diagnostics:StackTraces` is — both off without the key, whatever the
  environment's name (they were on in Development).
- **The environment file and the Seq sink are what the deployment says, in any environment:** the environment file is
  read when it exists (it was required in Production) — a deployment without it stops at the first key it misses,
  naming it; the logs go to Seq when the environment names the sink, its address then an absolute http or https one (it
  was required in Production).
- The queries an index must serve are built in one place — a player's conversations, a pair's, a conversation's pending
  invite — and the list test reads the plan of the very query the repository runs: a player's conversations through the
  indexes of both seats, a pair and a pending invite through their unique indexes. The second seat's index is named in
  the model by the name it had: the schema is the same, its one migration made anew. The database is shown to refuse a
  second conversation of a pair and a second pending invite of a conversation written straight through the context.
- The endpoint tests assert a refusal whole — its status, its code and its trace id — where they read the status alone,
  and an invite created in one scope is read back in another (the first returned it from its own tracking).

### Dependencies

- Bumped `Platform.Shared.*` to **1.34.0**, past **1.33.1**. 1.34.0 (breaking) types an endpoint's answer (`ToResponse`:
  a success without a value 204, with one 200 and the value), names every answer in the API document, publishes the
  document and an error's stack by the deployment's settings, keeps the cache's eviction in every command's pipeline (no
  command here names a key to evict: the cached participants never change) and refuses a number sent in quotes (no
  request body of this service carries a number). 1.33.1: the request log writes only the levels `Logging:LogLevel` lets
  through — at the default of Information a probe that answers is no longer written — and a start on an empty database
  logs no failed command of the migrations. The commit `/version` reports is read by the SDK's own Source Link: the
  repository's step that asked git for it is gone, and a test holds the stamp.
- Bumped `TurnBasedGame.Contracts` to **1.3.0**: one event of the identity service added, which this service does not
  consume.

## [0.6.1] - 2026-11-29

### Fixed

- **The database holds an invite to its conversation and an invite's history to its invite** (foreign keys): a row
  of neither was refused only by the code that wrote it. The schema's one migration is made anew.

### Dependencies

- Bumped `Platform.Shared.*` to **1.33.0** (a line per consumed message; an expired token refused after 30 seconds)
  and `TurnBasedGame.Contracts` to **1.2.0** (the identity service's new events, which this service does not consume),
  past 1.31.0, whose new package (a backend-for-frontend's) this service does not use. The tests assert an error answer — its status, its error code and its trace id — with the platform's helper
  (`ShouldBeProblemAsync`, `ShouldAllBeProblemsAsync`) in place of copies of their own and hand-written reads of the
  body: a status alone passes on a route that does not exist, and a list of answers is named whole.

## [0.6.0] - 2026-11-27

### Added

- **A release page on GitHub for every version:** the main pipeline publishes it after the tag — the version's section of this changelog, the image by digest and the changes since the version before. A version without a section here stops the run before anything is published.
- **The platform's shared checks hold every project** (`Platform.Shared.Build`, a global package reference): the .NET
  analyzers as errors, the banned APIs (the clock read directly among them), the reference checks between the layers,
  the audit of vulnerable packages. Every pull request is read by gitleaks too: secrets and the platform's text rules,
  over its commits.

### Changed

- **A request's body is at most 64 KB** (`Platform.Shared.*` **1.28.0**): a larger one is refused with 413
  `General.PayloadTooLarge` as it is read; a message is at most 2000 characters, so no route of this service needs more.
- **A caller whose token names no account is refused** (`Platform.Shared.*` **1.29.0**): a subject that is no id, or
  the empty one, is a 401 `General.Unauthorized` on every route that reads the caller — the empty id passed before, as
  a player of its own.
- **"Not found" is one answer, and it reveals nothing:** a conversation or an invite that is missing and one that is not
  the caller's answer the same 404 — `Conversation.NotFound` or `Invite.NotFound` — on reads and writes alike. A read
  answered the generic `General.NotFound`, and a write on someone else's conversation `Conversation.NotParticipant`,
  which told a stranger that the conversation exists. `Conversation.NotParticipant` now names only an invitee who is not
  in the caller's conversation.
- **The time is the service's clock** (`TimeProvider`): an invite's deadline, a message's time, a deletion's and a
  transition's are taken from the registered clock, not read by each entity — a test fixes the time it checks.
- **The probes are logged at Debug** (`Platform.Shared.*` **1.29.0**): a container's health check asks twice a minute.
- The messages' length is one constant for the validators, the domain's error and the column; the retry ladder left the
  settings (`Messaging:Retry`) — this service consumes nothing.

### Fixed

- **An admin reading a conversation that does not exist got an empty feed;** it is a 404 `Conversation.NotFound`, as
  for a player.
- **An invite's journal lost a transition:** an invite created and changed before its first save kept only its last
  transition, and every save asked the database whether its newest one was new. Every transition the save carries is
  written once, from what the context tracks.

### Dependencies

- Bumped `Platform.Shared.*` to **1.30.0**, past 1.29.0 and 1.28.0. 1.30.0 keeps the cache's read-through from putting
  back a value a write replaced while it read — the participants this service caches never change, so nothing changes
  here. From 1.29.0: the caller's id read by the platform (`RequireUserId`), a route
  closed unless it says otherwise (every route of this service already required a signed-in caller — `RouteAccessTests`
  holds the open ones to the probes and every admin route to the admin policy), the participants read through the
  platform's cache (`GetOrSetAsync`; its policy tested on the run's Redis), `xmin` and the audit columns mapped by the
  platform (the schema is the same — no migration). The tests take the fake clock of
  `Microsoft.Extensions.TimeProvider.Testing` **10.11.0**.
- **One .NET SDK, pinned by `global.json`** (10.0.404), locally, in CI and in the image: the runner image also carries
  a newer SDK, which `dotnet` took without the file — its analyzers differ from the ones a developer runs.

## [0.5.0] - 2026-11-21

### Added

- **Docker learns that the service is ready, not only started:** the image's health check runs the service itself with
  `--healthcheck`, which asks the running process's `/ready` on the loopback and exits 0 or 1 without starting
  (`Platform.Shared.*` **1.27.0**; the image has no shell, so the check is the service) — every 5 seconds in its first
  minute, every 30 seconds after. `docker compose up --wait` and `depends_on: service_healthy` wait for it.

### Dependencies

- Bumped `Platform.Shared.*` to **1.27.0** (the readiness probe), past 1.26.0 (the object storage, which this service
  does not use).
- CI: the main pipeline's Docker actions move to the versions that run on Node.js 24 (`docker/setup-buildx-action@v4`,
  `docker/login-action@v4`, `docker/build-push-action@v7`); the earlier ones ran on Node.js 20, which GitHub's runners
  deprecated.

## [0.4.0] - 2026-11-20

### Added

- The service image: a two-stage `Dockerfile` — built in the .NET SDK image, run on the chiseled ASP.NET Core 10.0.15
  runtime (no shell, a non-root user), both base images pinned by digest; the package-feed token is a BuildKit secret
  that never lands in a layer.
- The main pipeline: a merge to `main` runs the gate again, pushes the image to GHCR (tags: the version and
  `sha-<commit>`) and puts the annotated tag `vX.Y.Z`, naming the image digest, on the merge commit; a version already
  tagged stops the run, so every merge to `main` carries a new version.

### Changed

- **A deployment's environment comes from its environment file** (`Platform.Shared.*` **1.25.0**): the service reads `/run/secrets/environment.json` over `appsettings.json` as its last configuration layer, and in Production it does not start without it. `appsettings.json` keeps only the behaviour — the log levels, the retry ladder, the token audience, the console log: the database, Redis, the broker, the identity provider and Seq left it with their `localhost` defaults, so a deployment that forgets one stops at start, naming the key, instead of reaching for `localhost`. The local stack gives the same keys as environment variables.
- **A missing connection string is named at start:** the committed `ConnectionStrings:Default` was an empty string, which passed the service's own check, and without the database's address the service failed later in the driver, at its first migration, naming nothing. The database registration now reads the key itself and refuses a missing or empty one by its name.
- **The logs go to Seq when the environment names it:** in Production `Serilog:WriteTo:Seq:Args:serverUrl` is required, elsewhere optional — the tests no longer ship their logs to a local Seq.
- **The identity provider's address decides whether its metadata needs https:** `Auth:RequireHttpsMetadata` is gone — an `Auth:Authority` on https is reached over https only, plain http is accepted only for a local one.
- **Redis is read from `ConnectionStrings:redis` only** (the name the local stack gives it); `Redis:ConnectionString` is gone.

### Security

- **Each package is restored from one source only** (`packageSourceMapping` in `nuget.config`): `Platform.Shared.*`
  from the platform's feed, `TurnBasedGame.*` from the product's, everything else from nuget.org — the image's build
  too. NuGet took a package from whichever source answered first, so the same id and version published on nuget.org
  could have reached a build (the warning NU1507 said so).

### Dependencies

- Moved the .NET packages to the security servicing release **10.0.15** (from 10.0.13), the local `dotnet-ef` tool with them.
- Bumped `Platform.Shared.*` to **1.23.1** (its own .NET packages on 10.0.15; nothing changes here), then **1.25.0** (the environment file; the database and Redis read by their registrations; https from the identity provider's address; Seq required in Production).

## [0.3.0] - 2026-11-09

### Changed

- **Explicit nulls on every channel** (`Platform.Shared.*` **1.10.0**): HTTP responses, bus messages and the participant cache write a null property as `"field": null` instead of omitting it (0.2.1 below still omitted nulls). Readers are unaffected.
- **One error contract for the frontend** (`Platform.Shared.*` **1.11.0**): a validation error is a list of `{ field, code, message, params }` under the request's own field names (`body`, `otherPlayerId`, `inviteeId`) with stable codes (`Validation.NotEmpty`, `Validation.NotEqual`, …) — **breaking for a client that parsed the old `errors` dictionary**. A request that cannot be bound is a 400 naming the field, and every error status answers with a problem body carrying `errorCode` + `traceId`, including 401, 403 and an unknown route.
- **The platform request pipeline:** request validation runs in the shared `ValidationBehavior` (the local copy is gone), and the error middleware runs first, so a failure in authentication answers with a problem body, not an empty 500.
- `Messaging:Retry` is configured (1 s, 5 s, 15 s) for the consumers this service will get; it has none yet. The events it publishes keep the trace of the request that caused them through the outbox into every consumer.
- **Redis is only a cache** (`Platform.Shared.*` **1.14.0**): while Redis is down the conversation participants are read from the database, and `/ready` reports Redis `degraded` with the service still ready. `/ready` also reports the outbox (`degraded` once an event has waited longer than `Messaging:Outbox:MaxAge`, 1 minute) — a publisher with no consumers learns of a broker outage only this way.
- **The database schema is named in snake_case** — every table, column, key and index. Needs the regenerated `InitialCreate` (reset the local database once).
- **The admin routes use the platform's admin policy** (`PlatformPolicies.Admin`), not a policy name typed by hand.
- **The client's address behind a proxy** is read from `X-Forwarded-For` only when the request comes from a proxy listed in `ForwardedHeaders:KnownProxies` / `ForwardedHeaders:KnownNetworks` (none by default — the header is ignored), so the logs see the player, not the proxy (`Platform.Shared.*` **1.14.0**).
- **The service does not start without its settings** (`Platform.Shared.*` **1.17.0**): the `Auth` section (the identity provider's absolute address, the audience) and `RabbitMQ:Host` are required — a missing or invalid value stops the start with the key's name, instead of a silent fallback to `localhost` that would reject every token in production.
- **The service starts only on the platform's database** (`Platform.Shared.*` **1.18.0**): UTF-8, collated by PostgreSQL's built-in `C.UTF-8` provider (PostgreSQL 17+) — otherwise it stops before its migrations, naming what differs. **Reset the local database's volume** (a cluster created with the image's default is collated by libc).
- **Log levels come only from `Logging:LogLevel`** (`Platform.Shared.*` **1.16.0**): Serilog writes, it no longer filters (`Serilog:MinimumLevel` is gone); a command's end is logged at Information, a query's at Debug, a request slower than `SlowRequests:Threshold` (500 ms) as a Warning.
- **A conversation's messages are a feed read by cursor** — `GET /conversations/{id}/messages` and the admin's `GET /admin/conversations/{id}/messages` take `limit` (1 to 100, 50 by default), `before` or `after` (a cursor) and `sort` (`-id`, newest first — the default — or `id`), and answer `{ items, nextCursor, hasMore, previousCursor }` instead of `page`/`pageSize` and a total — **breaking** for a client of either. A chat scrolls back with `before` its `nextCursor` and, after a reconnect, reads what arrived with `after` its `previousCursor`; messages sent meanwhile never shift a page. One index (`conversation_id`, `id`) serves both reads (`InitialCreate` was regenerated — reset the local database once).
- **The invite milestones and an admin's broadcast are logged:** an invite created, accepted, declined, cancelled or expired, and a broadcast, each write one Information line naming the invite or the conversation by id; who acted is the request's `UserId`, on every line. A message's text and a broadcast's body are never logged. Every line is a source-generated method (`[LoggerMessage]`).
- **"My invites" lists only the active ones** (`GET /invites/mine`): pending and before their deadline, sent and received, the newest first, at most 100 — it listed every invite the player ever had, without a bound. Partial indexes holding only the pending invites serve it. **Breaking** for a client that read resolved invites there (each is still at `GET /invites/{id}`).

### Fixed

- **A crash at startup exited with code 0:** the startup failure was logged and swallowed, so an orchestrator saw a clean exit and would not restart the service. The failure is now rethrown and the process exits with an error.
- **`/ready` answered 500 and checked nothing** (the health check service was never registered). It now checks the service's own dependencies — the database, Redis and the bus (`Platform.Shared.*` **1.13.0**): a failing database makes the service unready (503). `/health` still checks nothing.
- **Two conversations for one pair, two pending invites in one conversation.** "Find or create" checked and then inserted, so two requests at once (both players opening their chat, a double submit) both found nothing and both inserted — the pair's history split between two conversations, and a conversation got two pending invites. A conversation now stores its pair in one order under a unique index, and a conversation holds at most one pending invite (a partial unique index); `StartConversation` and `CreateInvite` take a transaction lock on the pair or the conversation first, so the second request waits for the first and gets its conversation — or a 409 `Invite.AlreadyPending` — instead of a duplicate or a 500. `InitialCreate` was regenerated (reset the local database once).
- **An expired invite blocked the conversation's next one for good.** Expiry is lazy (only `accept` checks it), so an invite whose time was up stayed pending, and every new invite in that conversation was refused as `Invite.AlreadyPending` until the inviter cancelled it. A new invite now closes an expired pending one (it becomes `Expired`, and its expiry event goes out) and takes its place in the same transaction. A read still shows such an invite as pending until then: its `expiresAt` is the truth.
- **A message's preview could end in half a character.** The preview in the message events was cut at 120 UTF-16 units, so an emoji at the cut (a surrogate pair) left half a character — shown as "�" — and an emoji with a skin tone could lose its tone. The preview is now cut between graphemes.
- **A database or Redis that was temporarily unreachable answered 500** (`General.Internal`); it now answers `503 General.ServiceUnavailable` with `Retry-After` (`Platform.Shared.*` **1.14.0**). A request the client aborted is no longer logged as an error, and a unique-index violation answers 409 `General.Conflict`, not 500.
- **A message page of `page=0` or of a negative size answered 500** (a negative offset reached the database), and a page's size had no bound. The feed's `limit`, `before`/`after` and `sort` are checked — a bad one is a 400 under its own field.

### Removed

- The repository method that read expired pending invites (`GetExpiredPendingAsync`): nothing called it — there is no background expiry.

### Dependencies

- Removed the unused `OpenIddict.AspNetCore` / `OpenIddict.EntityFrameworkCore` **6.1.0** version pins from `Directory.Packages.props` — no project ever referenced them (the service validates JWTs locally via `Platform.Shared.Security`); no behavioural change.
- Bumped `Platform.Shared.*` to **1.10.0**, then **1.11.0**, then **1.13.0**, then **1.18.0** (with `Platform.Shared.Validation`), then **1.18.1** (the migration lock is released on the connection it was taken on — a later start no longer waits for a lock left behind), then **1.19.0**, then **1.20.0** (no request of this service carries an enum), then **1.21.0** (a rejection is logged without a stack), then **1.22.0** (a test helper of the BFFs, nothing changes here), then **1.23.0** (the tests' containers, host, header sign-in and schema check now come from `Platform.Shared.Testing`, which also brings the container packages); the integration tests use the new `Platform.Shared.Testing` (quiet test host), the platform's images (PostgreSQL 18.3 created as the platform's, Redis 8.6, RabbitMQ 4.3) and an unreachable broker instead of the local one; they read the business log lines with `Microsoft.Extensions.Diagnostics.Testing` **10.11.0**.
- The application layer references `Platform.Shared.Validation` (the list rules) instead of `Platform.Shared.Web`, which it never used, and the unused `Platform.Shared.Storage` is gone.
- CI: the PR pipeline runs on `ubuntu-24.04` (pinned deliberately) with `actions/checkout@v7` and `actions/setup-dotnet@v6` (Node 24); the format gate also runs the analyzers.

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
