# BettingApi

A sportsbook REST API built with .NET 10. This is a demo project, not a production system. Real sportsbook backends have considerably more complexity: separate services for risk management, odds feeds from third-party providers, KYC/AML pipelines, regulatory reporting, and high-availability infrastructure. This project models the core transactional loop in a single deployable service.

## What it does

Users register, deposit funds, browse upcoming sporting events, and place bets on selections. When an event finishes, an admin settles it by specifying the winning selection per market. Winning bets are paid out automatically and every balance change is recorded in an append-only transaction ledger.

## Tech stack

- .NET 10 / ASP.NET Core
- Entity Framework Core 10 with PostgreSQL
- JWT authentication with refresh token rotation
- Swashbuckle for API documentation
- xUnit + Moq + Shouldly for unit tests
- Docker Compose for local infrastructure

## Running locally

Prerequisites: Docker, .NET 10 SDK.

```bash
git clone <repo-url>
cd BettingApi

# start postgres
docker compose up -d

# apply migrations and seed data
dotnet ef database update --project BettingApi

# run the api
dotnet run --project BettingApi
```

API docs available at `http://localhost:<port>/docs`

Two accounts are seeded on first run:

| Username | Password | Role  |
|----------|----------|-------|
| admin    | admin123 | Admin |
| user     | user123  | User  |

The regular user starts with a 500.00 balance so you can test bet placement without going through the deposit flow.

## Running tests

```bash
dotnet test
```

## Project structure

```
BettingApi/
  Controllers/
    Admin/          # admin-only endpoints
    Auth, Bets, Events, Wallet controllers
  Services/         # business logic
  Repositories/     # data access, one interface per aggregate
  Models/
    Enums/
  Dtos/
    Request/
    Response/
  Data/             # DbContext, seeder, UnitOfWork
  Middleware/       # global exception handling
  Extensions/       # IServiceCollection extensions
  Exceptions/       # DomainException
  Common/           # Result<T>
BettingApi.Tests/
  Services/         # unit tests for BetService, WalletService, EventService
```

## API overview

### Public

| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | /api/auth/login | Get access and refresh tokens |
| POST | /api/auth/register | Create a new account |
| POST | /api/auth/refresh | Rotate refresh token |

### Authenticated users

| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | /api/auth/revoke | Revoke a refresh token |
| DELETE | /api/auth/revoke-all | Revoke all sessions |
| GET | /api/auth/me | Get current user profile |
| GET | /api/wallet | Current balance |
| GET | /api/wallet/transactions | Full transaction history |
| POST | /api/wallet/deposit | Create a deposit request |
| GET | /api/wallet/deposits | List deposit requests |
| GET | /api/events | List upcoming and live events |
| GET | /api/events/{id} | Event detail with markets and odds |
| POST | /api/bets | Place a bet |
| GET | /api/bets | List your bets |
| GET | /api/bets/{id} | Bet detail |

### Admin only

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | /api/admin/users | List all users |
| GET | /api/admin/users/{id} | User detail |
| PATCH | /api/admin/users/{id} | Update user |
| DELETE | /api/admin/users/{id} | Delete user |
| POST | /api/admin/wallet/deposit/{id}/approve | Approve a deposit request |
| POST | /api/admin/events | Create event with markets and selections |
| POST | /api/admin/events/{id}/settle | Settle event and pay out winning bets |

## Architecture

Single-project layered architecture. Clean Architecture and microservices were deliberately ruled out for this scope. The layers are:

- **Controllers** handle HTTP only: routing, model binding, response shaping. No business logic.
- **Services** contain all business rules. They depend on repository interfaces, never on DbContext directly.
- **Repositories** own all EF Core access. One interface per aggregate root.
- **UnitOfWork** wraps database transactions. Injected into services that need multi-step atomic operations.

This keeps business logic testable without a database. All unit tests mock the repository interfaces.

## Key design decisions

**Wallet balance is never read-then-written in application code.** All mutations use parameterised SQL with a conditional check:

```sql
UPDATE "Wallets" SET "Balance" = "Balance" - @amount
WHERE "Id" = @id AND "Balance" >= @amount
```

This prevents race conditions under concurrent requests. If two bet placement requests arrive simultaneously for the same wallet, one will succeed and the other will get zero rows affected and be rejected as insufficient balance. No optimistic concurrency, no application-level locks needed.

**Odds are snapshotted at bet placement time.** The `OddsAtPlacement` field on a bet is written once and never updated. The player is always paid at the odds displayed to them at the time they placed the bet, regardless of subsequent market movement. This is both a regulatory requirement in most gambling jurisdictions and a basic fairness expectation.

**The transaction table is append-only.** Every balance change produces a new row: deposits, withdrawals, bet stakes, bet winnings, refunds. Rows are never updated or deleted. This gives a complete audit trail and means wallet balance can always be verified by summing transactions. Gambling regulators typically require operators to be able to reconstruct any historical balance state.

**Settlement is wrapped in a database transaction.** Settling an event touches multiple tables: selection winner flags, bet statuses, wallet balances, and transaction ledger entries. All of this commits together or not at all. A crash mid-settlement does not leave some bets paid out and others pending.

**Idempotency keys on bet placement.** If a client times out and retries, a naive implementation places the bet twice and deducts the stake twice. The idempotency key has a unique index. The second request returns the original bet with no side effects.

**Deposit requests are a separate entity from transactions.** A deposit is a request with a lifecycle (Pending, Completed, Failed). A transaction is a completed ledger entry. They serve different purposes. A transaction row is only created when a deposit reaches Completed. In a real system the deposit would be confirmed by a webhook from the payment provider. Here it is approved manually by an admin to simulate that flow.

**DomainException carries an HTTP status code.** Services throw `DomainException("message", 404)` or `DomainException("message", 400)`. The global middleware catches it and returns the right status code with a consistent JSON error body. Controllers stay clean.

**Result\<T\> for auth operations.** Login and refresh return `Result<LoginResponseDto>` instead of a tuple. The controller checks `result.IsFailure` and uses `result.StatusCode` directly. This avoids hardcoding status codes in the controller and makes the service contract explicit.

## Known limitations

These are things that would be required in a production system but are out of scope for a demo project.

**Security**
- No rate limiting. Login, register, and bet placement endpoints have no request throttling. In production you would apply a sliding window rate limit per IP using ASP.NET Core's built-in `AddRateLimiter` middleware.
- No CAPTCHA. Registration and login have no bot protection. Automated credential stuffing and account creation are possible.
- No input sanitisation beyond model validation attributes. A production system would apply additional checks depending on the regulatory environment.

**Async**
- No CancellationToken propagation. None of the async repository or service methods accept a CancellationToken. In production every I/O call should accept one so in-flight requests can be cancelled cleanly when a client disconnects or a timeout fires.

**Data**
- Odds are static. In a real sportsbook odds change continuously based on trading activity. There is no odds feed or pricing engine. Syncing live fixtures from an external provider (e.g. Sportradar) is also not implemented.
- No caching. Event listings and odds are fetched from the database on every request. A production system would cache frequently-read data in Redis with short TTLs, especially for live events where read volume is high.
- No soft delete. Deleting a user removes them permanently. Production systems typically soft-delete to preserve referential integrity and audit history.
- Deposit confirmation is manual. Approving a deposit requires an admin API call. Real payment integration would receive a webhook from the payment provider and confirm automatically.

**Infrastructure**
- Single database. Everything runs against one Postgres instance with no read replicas, connection pool tuning, or query timeout configuration beyond EF Core defaults.
- No health check endpoints. A production service would expose `/health` and `/ready` for load balancer and orchestrator probes.
- No structured logging beyond what the default ASP.NET Core provider gives. A production system would ship logs to a centralised sink (e.g. Seq, Datadog, ELK) with correlation IDs per request so you can trace a bet placement across all service calls.
- No background jobs. Tasks like expiring stale deposits, cleaning up old refresh tokens, or sending settlement notifications would run as hosted services or a separate worker in production.
- No secrets management. JWT keys, database credentials, and other sensitive config are stored in appsettings.json and environment variables. A production system would use a secrets manager such as AWS Secrets Manager, Azure Key Vault, or HashiCorp Vault, and never commit credentials to source control.