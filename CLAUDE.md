# SmartProcure – rules for Claude Code

Multi-tenant procurement and inventory SaaS. .NET 10, EF Core 10, SQL Server / Azure SQL, Angular 22 in `web/` (Phase 3+).

## Specs (source of truth)
- Phase 1 Architecture & Analysis v1.3 (approved): https://claude.ai/artifact/LrYAatVtdrCd62t13WizmH
- Phase 2 Database Design & Multi-Tenancy (done): https://claude.ai/artifact/Xzw5KhUASpdfGbaQ8x9vrM
- Phase 3 Authentication, Registration & Onboarding (approved 2026-12-09, defaults for all open decisions): https://claude.ai/artifact/Vinpf9UQxdWJ6ifKDeKHLk
Follow them. Ask before deviating, and update the spec when a decision changes.

## Non-negotiable tenancy rules
- Every tenant-owned entity inherits `TenantEntity` (or `AuditableTenantEntity` / `AggregateRoot`). Never set `TenantId` by hand; the write guard stamps it.
- Never read a tenant id from a request body, route, query string or header. Use `ITenantContext` only.
- Never call `IgnoreQueryFilters` with `QueryFilters.Tenant` outside platform code. Ignoring `QueryFilters.SoftDelete` is fine.
- Raw SQL / Dapper must run on a connection opened by `AppDbContext` (so SESSION_CONTEXT is set) and must still filter by `TenantId`.
- Background jobs carry `TenantId` in the message and call `ITenantContextSetter.SetTenant` before touching data.
- Every new tenant table needs: entity + `IEntityTypeConfiguration` in `Configurations/App`, a `DbSet` on `AppDbContext`/`IAppDbContext`, regenerated `tenant-security.sql` (run the Isolation tests), a migration calling `migrationBuilder.ApplyTenantSecurity()`, and a row in the isolation tests.

## Data rules
- Money: `decimal(19,4)` + `CurrencyCode char(3)`; exchange rates `decimal(19,8)`; quantities `decimal(18,4)` in base units; factors `decimal(18,6)`.
- Timestamps UTC `datetime2(3)`. Translatable names are `TranslatedText` (JSON). Custom fields are JSON validated against definitions.
- Enums are `byte`, explicit values, never renumbered; each has a CHECK constraint (`HasEnumCheck`).
- No hard deletes on documents or append-only tables. Master data is soft-deleted (`ISoftDeletable`).
- Unique indexes on tenant tables lead with `TenantId`. FKs are `DeleteBehavior.NoAction`.

## Workflow
- `dotnet build` and `dotnet test` before every commit. Isolation tests must pass (Docker required).
- Small commits, one step of the Phase 2 plan (spec section 9) at a time.

## Phase 2 status
Done: steps 1–3 (skeleton, domain base, tenancy plumbing), step 4 for platform/identity (5 tables), org (13), catalog (7),
supplier (6), process (10), procurement (9), inventory (12) with `IInventoryPostingService`, common (10) with `AuditInterceptor`, domain events and the outbox, the remaining platform/identity/ref tables (13) with the catalog seeder, document numbering and tenant provisioning (step 7), RLS + composite tenant FKs (generated script), isolation tests 6–12, architecture tests.

Next, in order (spec section 4 has every column, key and index):
1. ~~`supplier` schema – 6 tables.~~ Done; its migration is generated with `./scripts/add-migration.sh App_0004_Supplier`.
2. ~~`process` schema – 10 tables.~~ Done; migration `./scripts/add-migration.sh App_0005_Process`.
3. ~~`procurement` schema – 9 tables.~~ Done; migration `./scripts/add-migration.sh App_0006_Procurement`.
4. ~~`inventory` schema – 12 tables + `IInventoryPostingService` (spec section 5.3).~~ Done; migration `./scripts/add-migration.sh App_0007_Inventory`.
5. ~~`common` schema – 10 tables, `AuditInterceptor` writing AuditLogs, outbox.~~ Done; migration `App_0008_Common`.
6. ~~Remaining platform/identity/ref tables (PlanFeatures, Industries, IndustryTemplates, ModuleDefinitions, PermissionDefinitions, PlatformUsers, RefreshTokens, VerificationTokens, SupplierAccounts, ref.*).~~ Done; migration `Platform_0002_Catalog` (`-Platform`).
7. ~~Document numbering service (spec 5.1), TenantProvisioningService + Restaurant template (spec 7.3).~~ Done; no new tables.

Phase 2 is complete.

## Phase 3 status (spec section 12, one PR per step)
1. ~~Sign-in core~~ Done (`Platform_0003_Auth`).
2. ~~MFA~~ Done (`Platform_0004_Mfa`): TOTP (RFC 6238, own implementation in `Domain/Identity/Totp.cs`), recovery codes, Owner/platform-admin rule.
3. ~~Email~~ Done (no migration): Mailpit, `IEmailSender` (SMTP / ACS), English+Arabic templates, confirm email, forgot/reset/change password.
4. ~~Registration~~ Done (no migration): `/auth/register`, `/auth/slug-available`, Turnstile (`Captcha:SecretKey`; off when empty), daily suspension of unconfirmed trials.
5. ~~Authorization~~ Done (no migration): access levels on every endpoint, `IMemberAccessStore`, module and plan gating, `IDataScope`, tenant states, pv check, `/me`.
6. ~~Members and onboarding~~ Done (`App_0009_MemberJoinedAt`): invitations, roles, disable/enable, make-owner, plan user limit, the wizard.
7. ~~API isolation suite~~ Done (no migration): `ApiIsolationSuiteTests` generates isolation tests 1, 2 and 5 from `/openapi/v1.json`.
8. Angular shell — in progress (`/auth/slug-available` has its own `Auth:LookupPerMinute` limit, default 30): `web/` (see `web/README.md`), unit tests (Vitest) and the Playwright sign-up-to-invite run in CI.

## Angular rules (`web/`)
- Standalone components, signals, zoneless; Angular Material 3 for every control. No tokens in browser storage.
- Every string is a translation key present in both `core/i18n/en.ts` and `ar.ts` (a unit test compares them).
  CSS logical properties only, so Arabic (`dir="rtl"`) mirrors without extra rules.
- Map API error codes in `errors.*`. Forms showing their own errors pass `SKIP_ERROR_TOAST`.
- Route access: `signedInGuard`, `tenantGuard`, `permissionGuard(...)`, `onboardingGuard`; buttons: `*hasPermission`.
  In async guards, `inject()` everything before the first `await`.
- A `<form>` without `[formGroup]` must use `(submit)="$event.preventDefault(); …"`: `(ngSubmit)` only works with
  `[formGroup]`, otherwise the browser submits and reloads the page.
- `npm test` and `npx ng build` must pass; give `data-testid` to what `e2e/` touches. CI runs the e2e journey against
  docker-compose (SQL Server, Mailpit) and the real API.

## Auth rules
- `IAuthService` (Persistence/Identity) is platform code on PlatformDbContext; the API owns token signing (`JwtAccessTokenIssuer`).
- Access token 15 min (`sub`, `tid`, `mid`, `pv`, `sid`, `amr`); refresh token only in the `__Host-sp_rt` HttpOnly cookie, rotated on
  every use, reuse revokes the family (`Auth:RefreshReuseGraceSeconds`, default 30, covers two tabs). Cookie endpoints require `X-Requested-With`.
- MFA: sign-in returns `202` with a 5-minute Data Protection challenge (`mfa_required` / `mfa_setup_required`); secrets are
  encrypted with `ISecretProtector`; a TOTP step is accepted once (`MfaLastTimeStep`). Owners and platform admins cannot sign in
  or stay signed in without MFA.
- Emails go through the outbox: queue `AccountEmailMessages.*` with ids only (`PlatformOutbox.EnqueueAsync` from platform code);
  `AccountEmailHandler` creates the token when sending and voids older links. Links come from `App:PublicUrl`, never the Host header.
  Locally read them in Mailpit (http://localhost:8025). Passwords: `PasswordPolicy` (10+ chars, not common).
- Every endpoint declares exactly one access level: `AllowAnonymous()`, `RequireSignedIn()` (account endpoints, no
  organization needed), `RequireMember()`, or `RequirePermission(PlatformCatalog.Permissions.X)`. Never check role names.
  An architecture test (`AuthorizationTests`) fails the build otherwise; the fallback policy requires a signed-in user.
- `TenantResolutionMiddleware` gates member/permission endpoints: Suspended 403, ReadOnly 423 on writes, inactive
  membership 403, token pv older than `PermissionsVersion` 401 `auth.permissions_changed`. Account endpoints skip these.
- Effective permissions come from `IMemberAccessStore` (cached 60 s): role grants (Owner = every tenant permission),
  kept only for core modules or modules switched on in `TenantModules` and included in the current plan. After changing
  roles, status or pv call `Invalidate(tenant, member)` and bump `PermissionsVersion`; after changing role permissions,
  modules or the plan call `InvalidateTenant(tenant)`.
- Handlers narrow lists with `IDataScope.For(permission)` and check records with `EnsureCovers(...)` (403 `scope.forbidden`)
  after loading them (another tenant's record is 404). Creating shared records needs `EnsureOrganizationWide`.
- Members (`IMemberService`): you grant only permissions and scopes you hold; the Owner role is never granted by
  invitation (only `make-owner`, Owner only, target needs MFA); at least one active owner stays; Invited + Active count
  against the plan's Users limit (`IPlanLimits`; no current plan = no limit); disabling bumps pv and revokes refresh tokens
  for that tenant only. Enabling someone who never joined (`JoinedAt` null) makes them Invited again with a new link.
- Invitation tokens travel in request bodies (`/auth/invitations/preview`, `/accept`), never in URL paths (request logs).
  `MemberInvited` outbox messages carry the membership id; `MemberInviteEmailHandler` creates the 7-day link and voids older ones.
- Onboarding (`IOnboardingService`) progress is `onboarding.completedSteps` = `{"value":[…]}`; step 1 cannot be skipped;
  step 4 calls `InvalidateTenant`. API JSON writes enums as names (`JsonStringEnumConverter`); requests accept names or numbers.
- `ApiIsolationSuiteTests` probes every organization endpoint (from `/openapi/v1.json`, served in Development and
  Testing) with another organization's ids and a body `tenantId`, then compares a checksum of every victim row. A new
  endpoint is covered automatically; keep request and response DTOs typed (not raw `HttpRequest` bodies) so the
  generator sees their schemas, and name row ids `id` in responses.
- Sign-in answers never reveal whether an email exists. API tests live in `tests/SmartProcure.Isolation.Tests/Api` (`ApiFactory`).
After each schema: regenerate the security script, add a migration, extend the isolation tests.

## Stock rules
- Stock changes only through `IInventoryPostingService` (never write `InventoryBalances` or `InventoryTransactions` directly).
  It locks balance rows (UPDLOCK, HOLDLOCK) in a fixed order, is idempotent per (SourceType, SourceLineId, Type),
  and runs inside the execution strategy, so call it with no pending changes on the context.
- `InventoryTransactions` is append-only (DENY UPDATE, DELETE to app_tenant). Corrections are new movements.
- Negative stock is allowed only when the `inventory.allowNegativeStock` organization setting is `{"value": true}`.
  Organization settings are always JSON objects (ISJSON check); plain values are wrapped as `{"value": …}`.

## Platform catalog and reference data
- Modules, permissions (`Module.Resource.Action`), plans and industries live in `PlatformCatalog` constants. `PlatformCatalogSeeder`
  (run at API start unless `Seed:PlatformCatalog` is false) adds what is missing and never deletes; admins own plan values.
- `ref.*` (currencies, countries, languages, system units) is seeded with `HasData` in `ReferenceSeed`: add a row and a
  platform migration to extend it. app_platform may only read `ref`.
- Tokens are stored only as SHA-256 hashes (`TokenHash.Of`); secrets carry `[AuditIgnore]`.

## Numbering and provisioning
- Take document numbers with `IDocumentNumberService.NextAsync(key, branchId, date)` at submit/issue time. It runs in its own
  scope and short transaction; gaps are allowed, duplicates never. Standard keys are in `DocumentNumberKeys`.
- New tenants come only from `ITenantProvisioningService` (platform rows, then all tenant data in one transaction).
- Industry templates are `Persistence/Platform/Templates/<Industry>.v<N>.json`; never edit a published version, add `vN+1`.
  Industries without a template use `General`. `TemplatePayload.Validate()` runs at seeding, so a broken template fails deploys.

## Audit, events and the outbox
- `AuditInterceptor` writes `AuditLogs` for every tenant row in the same SaveChanges. Mark history tables `[NotAudited]`
  and secrets `[AuditIgnore]`. Interceptor order: AuditStamp, DomainEvents, Audit, TenantWriteGuard, SessionContext.
- Aggregates raise `BusinessEventOccurred`; `DomainEventsInterceptor` saves a `BusinessEvents` row and an `OutboxMessages`
  row with the change. Handlers implement `IOutboxHandler`, must be idempotent, and run with the message's tenant set.
- `OutboxMessages` and `BackgroundJobRuns` are not tenant-filtered: app_tenant may only INSERT outbox rows (so they must
  have no store-generated columns); the `OutboxProcessor` reads them as app_platform.

## Database rules beyond RLS
`Security/tenant-rules.sql` holds hand-written, idempotent rules (today: triggers that freeze published workflow and
request type versions). `ApplyTenantSecurity()` runs it after the generated script. Every table with a trigger must be
declared with `ToTable(..., t => t.HasTrigger("Name"))`, or EF Core's OUTPUT clause fails on save. Guard every batch with
`IF OBJECT_ID(N'[schema].[Table]', N'U') IS NOT NULL` so the script works at any migration.

## Adding a migration
`./scripts/add-migration.sh App_00NN_Name` (tenant tables) or `./scripts/add-migration.sh Platform_00NN_Name --platform`.
On Windows: `.\scripts\add-migration.ps1 App_00NN_Name` (add `-Platform` for platform tables) and `.\scripts\migrate.ps1`.
For tenant tables it wraps Up with `ApplyTenantSecurity()` and drops the RLS policy first in Down (the policy is
schema-bound). Append-only tables also need a `DENY UPDATE, DELETE ... TO app_tenant` line in
`deploy/sql/principals.dev.sql` and in the isolation fixture.
