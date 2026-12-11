# SmartProcure

Multi-tenant procurement and inventory management SaaS. This repository holds Phase 2: database design and multi-tenancy.

- Phase 1 Architecture (approved): https://claude.ai/artifact/LrYAatVtdrCd62t13WizmH
- Phase 2 Database Design & Multi-Tenancy: https://claude.ai/artifact/Xzw5KhUASpdfGbaQ8x9vrM
- Working board: https://claude.ai/artifact/LGJ9KotMLQ36gBD4N6G2oC

## Layout

```
src/
  SmartProcure.Domain           entities, value objects, core statuses (no dependencies)
  SmartProcure.Application      ITenantContext, IAppDbContext, dispatcher, validators, use cases
  SmartProcure.Persistence      AppDbContext (tenant), PlatformDbContext, interceptors, configurations, RLS script
  SmartProcure.Infrastructure   TenantContext, clock, connection resolver
  SmartProcure.API              JWT, tenant resolution middleware, ProblemDetails, endpoints
tests/
  SmartProcure.Domain.Tests        value objects and domain rules
  SmartProcure.Isolation.Tests     real SQL Server 2022 (Testcontainers): EF filters, write guard, RLS, composite FKs
  SmartProcure.Architecture.Tests  layer rules
deploy/sql/principals.dev.sql      app_tenant / app_platform database users
scripts/                           migrations helpers
```

## How tenant isolation works

1. **Token** – the tenant comes only from the signed JWT `tid` claim (`TenantResolutionMiddleware`).
2. **Application** – handlers use `ITenantContext`; no tenant ids in requests.
3. **EF Core** – named query filter `Tenant` on every `ITenantOwned` entity; `TenantWriteGuardInterceptor` stamps and guards `TenantId`.
4. **SQL Server** – `TenantSessionContextInterceptor` sets `SESSION_CONTEXT('TenantId')` on every connection; Row-Level Security filters and blocks by it; composite `(TenantId, XId)` foreign keys stop cross-tenant references.

`src/SmartProcure.Persistence/Security/tenant-security.sql` is generated from the EF model. The `SecurityScriptTests` test regenerates it when the model changes.

## First run (macOS, Apple Silicon)

Prerequisites: .NET 10 SDK, Docker Desktop.

```bash
docker compose up -d                      # SQL Server 2022 on localhost:1433
dotnet build SmartProcure.slnx            # fix anything the compiler reports first (see note below)
dotnet test SmartProcure.slnx             # domain, architecture and isolation tests (isolation needs Docker)
./scripts/create-initial-migrations.sh    # once: Platform_0001, App_0002, App_0003_TenantSecurity
./scripts/migrate.sh                      # applies migrations + creates app_tenant / app_platform
dotnet user-secrets set "Jwt:SigningKey" "$(openssl rand -base64 48)" --project src/SmartProcure.API
dotnet run --project src/SmartProcure.API
```

Try it in Development: `POST /api/v1/auth/register`, open the confirmation email in Mailpit (http://localhost:8025), confirm, sign in and set up two-step sign-in, then call `GET /api/v1/me/permissions` and `GET /api/v1/branches` with the bearer token. Swagger UI is at http://localhost:5080/swagger.

> **Note:** this code was written without a .NET SDK available, so it has not been compiled yet. Expect a few compiler fixes on the first build. `TreatWarningsAsErrors` is off until the first green build; turn it on in `Directory.Build.props` afterwards. Package versions in `Directory.Packages.props` should be bumped to the latest 10.0.x patches.

## Production migrations

```bash
dotnet ef migrations bundle --context PlatformDbContext --project src/SmartProcure.Persistence -o platform-migrate
dotnet ef migrations bundle --context AppDbContext --project src/SmartProcure.Persistence -o app-migrate
./platform-migrate --connection "$PLATFORM_ADMIN_CONN" && ./app-migrate --connection "$APP_ADMIN_CONN"
```

Platform migrations always run first, because tenant tables reference `platform.Tenants`.
