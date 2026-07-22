# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project overview

TodoApi is a .NET 10 Web API using a layered ("onion") architecture with CQRS via MediatR. Despite the name, the codebase currently only implements authentication (register/login) — there is no Todo domain yet.

## Commands

- Build: `dotnet build TodoApi.slnx`
- Run the API: `dotnet run --project src/06.WebApi` (Swagger UI is served at the app root, not `/swagger`)
- Run all tests: `dotnet test src/06.WebApi/TodoApi.Application.Tests/TodoApi.Application.Tests.csproj`
- Run a single test: `dotnet test src/06.WebApi/TodoApi.Application.Tests --filter "FullyQualifiedName~LoginCommandHandlerTests.Handle_ValidCredentials_ReturnsSuccessWithJwtToken"`
- EF Core migrations (invoked from repo root; canonical examples in `src/05.Infrastructure/Models/Migrations/DotnetEF.txt`):
  - Add: `dotnet ef migrations add <Name> --context AppDbContext --project src/05.Infrastructure --startup-project src/06.WebApi --output-dir Models/Migrations`
  - Apply: `dotnet ef database update --project src/05.Infrastructure --startup-project src/06.WebApi`
  - List: `dotnet ef migrations list --project src/05.Infrastructure --startup-project src/06.WebApi`
  - Remove last: `dotnet ef migrations remove --project src/05.Infrastructure --startup-project src/06.WebApi`

Note: the solution file is `TodoApi.slnx` (the newer XML solution format) — there is no `.sln`. Its `/tests/` folder entry points at `src/06.WebApi/TodoApi.Application.Tests`; the repo-root `tests/` directory is empty and unused.

## Architecture

Five projects, numbered by layer; each only depends on the ones with a lower number:

- **02.Domain** — no project dependencies. Entities (`User`) and marker interfaces (`IHasKey`, `ICreatable`, `IModifiable`, `IDeletable`, `IHasFile`) plus abstract base classes (`Entity`, `AuditableEntity`, `FileEntity`) that entities derive from for id/audit/file columns.
- **03.Shared** — no project dependencies (uses FluentValidation). Cross-cutting types shared by Application and WebApi: `BaseResponse` (the API's uniform response envelope — `ResponseCode`, `ResponseMessage`, `AdditionalInfo`) and request DTOs (`LoginRequest`, `RegisterRequest`).
- **04.Application** — depends on Domain + Shared. CQRS via MediatR: each file under `Commands/` (e.g. `LoginCommand.cs`) defines both the `IRequest` and its `IRequestHandler` together. `Common/` holds `JwtTokenGenerator`, `PasswordHasher` (Argon2id), and the `IAppDbContext` abstraction the handlers depend on instead of a concrete EF context. Wired up via `DependencyInjection.AddApplication()`.
- **05.Infrastructure** — depends on Application + Domain. EF Core implementation: `Models/AppDbContext` implements `IAppDbContext` and overrides `SaveChangesAsync` to stamp `Created`/`Modified` by scanning `ChangeTracker` entries for `ICreatable`/`IModifiable`; `Models/SqlTimingInterceptor` logs SQL execution duration via `DbCommandInterceptor`. Wired up via `DependencyInjection.AddInfrastructure()` → `AddSqlServerPersistenceService()`.
- **06.WebApi** — ASP.NET Core host. `Areas/V1/Controllers` holds versioned controllers deriving from `ApiControllerBase` (exposes a lazily-resolved MediatR `ISender`); `Behaviors/LoggingBehavior` is a MediatR pipeline behavior that adds the endpoint path and request type to the logging scope for every command.

Request flow: Controller → MediatR command → Handler (via `IAppDbContext` + `Application/Common` services) → EF Core `AppDbContext` → SQL Server.

Key conventions:
- Handlers catch exceptions internally and always return a `BaseResponse` (`ResponseCode` `"200"`/`"400"`/`"500"`) rather than throwing — controllers always return HTTP 200 with the envelope describing the real outcome in its body.
- JSON uses snake_case property naming (configured in `Program.cs`) for both minimal APIs and MVC controllers.
- Routes are versioned through `ApiVersioning.V1` (`src/06.WebApi/Areas/ApiVersioning.cs`), base route `v1/[controller]`.
- Global fixed-window rate limiting (50 req/sec, keyed by authenticated user name or host) is configured in `Program.cs`.

## Testing

Tests use xUnit and the EF Core InMemory provider (`TestHelpers.CreateInMemoryDbContext()`), constructing handlers directly rather than going through DI or HTTP. Follow the existing pattern in `LoginCommandHandlerTests.cs`/`RegisterCommandHandlerTests.cs`: register a user via `RegisterCommandHandler` first, then exercise the handler under test against the same in-memory context.
