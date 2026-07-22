# TodoApi

A .NET 10 Web API using a layered ("onion") architecture with CQRS via MediatR.

> Despite the name, the codebase currently only implements authentication (register / login / refresh token) — there is no Todo domain yet.

## Architecture

Five projects, numbered by layer; each layer only depends on the ones with a lower number:

| Project | Depends on | Responsibility |
|---|---|---|
| `02.Domain` | — | Entities (`User`), marker interfaces (`IHasKey`, `ICreatable`, `IModifiable`, `IDeletable`, `IHasFile`), abstract base classes (`Entity`, `AuditableEntity`, `FileEntity`) |
| `03.Shared` | — | `BaseResponse` envelope, request DTOs (`LoginRequest`, `RegisterRequest`, `RefreshTokenRequest`) |
| `04.Application` | Domain, Shared | CQRS commands/handlers via MediatR, `JwtTokenGenerator`, `PasswordHasher` (Argon2id), `IAppDbContext` abstraction |
| `05.Infrastructure` | Application, Domain | EF Core `AppDbContext`, `SqlTimingInterceptor` |
| `06.WebApi` | all | ASP.NET Core host, versioned controllers, MediatR logging pipeline behavior |

Request flow: **Controller → MediatR command → Handler (via `IAppDbContext` + Application/Common services) → EF Core `AppDbContext` → SQL Server**.

Key conventions:
- Handlers catch exceptions internally and always return a `BaseResponse` (`ResponseCode` `"200"`/`"400"`/`"500"`) — controllers always return HTTP 200 with the envelope describing the real outcome in its body.
- JSON uses snake_case property naming for both minimal APIs and MVC controllers.
- Routes are versioned through `ApiVersioning.V1`, base route `v1/[controller]`.
- Global fixed-window rate limiting (50 req/sec, keyed by authenticated user name or host) is configured in `Program.cs`.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- A reachable SQL Server instance
- The [`dotnet-ef`](https://learn.microsoft.com/ef/core/cli/dotnet) global tool for migrations: `dotnet tool install --global dotnet-ef`

## Configuration

Connection string and JWT settings are read from configuration. Set them via `src/06.WebApi/appsettings.Development.json` (gitignored — create it locally) or environment variables:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=<host>;Database=<db>;User Id=<user>;Password=<password>;TrustServerCertificate=True;"
  }
}
```

`appsettings.json` also defines a `Jwt` section (`Key`, `Issuer`, `Audience`, `ExpiryMinutes`, `RefreshTokenExpiryDays`) — replace `Jwt:Key` with your own secret of at least 32 characters before running anywhere but locally.

## Building and running

```bash
# Restore & build the whole solution
dotnet build TodoApi.slnx

# Run the API
dotnet run --project src/06.WebApi
```

Swagger UI is served at the app root (e.g. `https://localhost:<port>/`), not at `/swagger`.

### Endpoints (`v1/auth`)

| Method | Route | Auth | Body |
|---|---|---|---|
| POST | `/v1/auth/login` | — | `{ "user": "...", "password": "..." }` |
| POST | `/v1/auth/register` | — | `{ "name": "...", "email": "...", "password": "..." }` |
| POST | `/v1/auth/refresh` | Bearer token | `{ "refresh_token": "..." }` |

All responses are wrapped in the `BaseResponse` envelope (`response_code`, `response_message`, `additional_info`).

## Database migrations

EF Core migrations are managed from the repo root (canonical examples in `src/05.Infrastructure/Models/Migrations/DotnetEF.txt`):

```bash
# Add a migration
dotnet ef migrations add <Name> --context AppDbContext --project src/05.Infrastructure --startup-project src/06.WebApi --output-dir Models/Migrations

# Apply migrations
dotnet ef database update --project src/05.Infrastructure --startup-project src/06.WebApi

# List migrations
dotnet ef migrations list --project src/05.Infrastructure --startup-project src/06.WebApi

# Remove the last migration
dotnet ef migrations remove --project src/05.Infrastructure --startup-project src/06.WebApi
```

## Running tests

Tests use xUnit and the EF Core InMemory provider (`TestHelpers.CreateInMemoryDbContext()`); handlers are constructed directly rather than going through DI or HTTP.

```bash
# Run the full test suite
dotnet test src/06.WebApi/TodoApi.Application.Tests/TodoApi.Application.Tests.csproj

# Run a single test
dotnet test src/06.WebApi/TodoApi.Application.Tests --filter "FullyQualifiedName~LoginCommandHandlerTests.Handle_ValidCredentials_ReturnsSuccessWithJwtToken"
```

When adding a handler test, follow the existing pattern in `LoginCommandHandlerTests.cs` / `RegisterCommandHandlerTests.cs`: register a user via `RegisterCommandHandler` first, then exercise the handler under test against the same in-memory context.

## Solution layout notes

- The solution file is `TodoApi.slnx` (the newer XML solution format) — there is no `.sln`.
- Its `/tests/` folder entry points at `src/06.WebApi/TodoApi.Application.Tests`; the repo-root `tests/` directory is empty and unused.
