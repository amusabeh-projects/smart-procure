# SmartProcure

Multi-tenant procurement and inventory app.

- **Code structure and mechanisms** follow the CompetitionHub reference project: projects, layers, naming, `Response<T>`, repository + unit of work, Mapster, localization files, JWT in localStorage, interceptors, guards, services and page triplets.
- **Look and feel** is SmartProcure's own original UI: Angular Material 3 (azure theme, system fonts that cover Arabic), Material Symbols icons, side navigation with a top bar, centered sign-in card, snack bars, dialogs and the QR code for two-step sign-in. Nothing visual comes from CompetitionHub.

```
SmartProcure/
├── back-end/      .NET 9 solution (SmartProcure.slnx): API, Application, Domain, Infrastructure, Shared
├── front-end/     Angular 21 app (SmartProcure.Web.esproj)
└── docs/
    ├── API-LIST.md         every implemented endpoint (76)
    └── PROMPT-LIBRARY.md   prompts for the next modules, in the same conventions
```

## What works

- **Sign-up** creates an organization on a 14-day Free Trial with its owner, a Main branch, a Main warehouse, a General category and 4 units.
- **Sign-in**: email and password. Owners always add a 6-digit authenticator code. First-time setup happens inside the sign-in page.
- **Organization settings**, plus users with 6 roles: Owner, Admin, Purchaser, Approver, Storekeeper, Requester.
  - The plan's limits on users, branches and warehouses are enforced.
  - New users get their credentials by email.
- **Master data** (list and form for each): branches, warehouses, departments, product categories, units of measure, products, suppliers.
- **Purchase requests**: lines, attachments, then Draft → Submitted → Approved / Rejected → Ordered.
  - Approvers can't approve their own requests.
  - The requester gets an email when a request is approved or rejected.
- **Purchase orders**:
  - Can be created blank or from an approved request.
  - Draft → Issued → Partially Received / Received, or Cancelled.
- **Goods receipts** against issued orders. They add stock and update the received quantities and the order status.
- **Stock**: balances (with low-stock filter), the movement log, and adjustments with a reason.
- **Dashboard** counts by role.
- **English and Arabic** across the whole UI, right-to-left included. API messages and dropdown names also switch to Arabic.

Each organization only ever sees its own data. `ApplicationDbContext` filters every tenant-owned table by the `TenantId` in the token, stamps it on new rows, and refuses writes to another organization's rows.

## Run it (Windows)

Prerequisites: .NET 9 SDK, SQL Server (LocalDB from Visual Studio, or the Docker SQL Server), Node 22.

```powershell
# 0. Once: trust the HTTPS development certificate (the front-end calls https://localhost:7061)
dotnet dev-certs https --trust

# 1. Back-end: create the first migration (once), then run. The API migrates and seeds on start.
cd back-end
dotnet tool restore --tool-manifest SmartProcure.API\dotnet-tools.json   # or: dotnet tool install --global dotnet-ef
dotnet ef migrations add InitialCreate --project SmartProcure.Infrastructure --startup-project SmartProcure.API
dotnet run --project SmartProcure.API --launch-profile https              # https://localhost:7061/swagger

# 2. Front-end
cd ..\front-end
npm install
npm start                                                                  # http://localhost:4200
```

- **Docker SQL Server instead of LocalDB.** In `SmartProcure.API/appsettings.Development.json`, set:
  `"DefaultConnection": "Server=localhost,1433;Database=SmartProcure;User Id=sa;Password=<your sa password>;TrustServerCertificate=True;"`
- **Email.** `appsettings.json` sends through `localhost:25`. Point `Email` at your SMTP server, or at Mailpit with `"SmtpHost": "localhost", "Port": 1025`. If mail fails, the action still succeeds.
- **JWT secret.** `appsettings.Development.json` has a development-only `Jwt:Secret`. For production, set your own (64 random characters) with `dotnet user-secrets` or environment variables.
- **Attachments.** Files are written to `DiskStoragePath` (`C:\smart-procure\` by default).

## Checked here vs. not

- **Front-end: checked here.**
  - `npm test` passes. It checks that every English text has an Arabic one.
  - The production build (`npx ng build`) passes with strict templates.
  - I looked at sign-in, two-step setup (with QR code), the dashboard, the requests list, a request and the request form, in English and Arabic.
- **Back-end: not compiled here.** This sandbox has no .NET SDK, and NuGet is blocked.
  - The code follows the copied CompetitionHub files line for line where it can.
  - I checked every `using` against the declared namespaces.
  - Still, run `dotnet build` first. Fix any compile error before creating the migration.
- **No migration is included.** `dotnet ef migrations add InitialCreate` above creates it from the model.

## Where it differs from CompetitionHub, and why

These are the only intentional deviations.

1. **Multi-tenancy (the main one).**
   - Added `ITenantEntity` and the tenant filter/stamp in `ApplicationDbContext`.
   - Added `TenantId`/`RoleId` to `ICurrentUserService`.
   - Added a `TenantId` claim to the JWT.
2. **`BaseRepository` fix.** Many methods called `query.IgnoreQueryFilters();` without using the result, so `ignoreQueryFilter: true` silently did nothing. They now assign it (`query = query.IgnoreQueryFilters();`). Sign-in and registration depend on this.
3. **File storage is tenant-safe.**
   - Uploads get random file names, so organizations can't overwrite each other's files.
   - Download and upload require sign-in.
   - Downloads only serve attachments that belong to your organization.
   - Delete now uses the real file name.
4. **Roles in the token.** `ClaimTypes.Role` is added so controllers can use `[Authorize(Roles = RoleNames.X)]`. CompetitionHub only had `RoleId`, with one admin guard.
5. **Localization by request.**
   - `LocalizationService` reads `Accept-Language` (en-US / ar-SA). CompetitionHub hard-codes en-US.
   - The front-end adds a `translate` pipe and a `LanguageService`, with texts in `shared/i18n/en.ts` and `ar.ts`.
   - In Arabic the whole page switches to right-to-left (`dir="rtl"`), and dates and numbers follow the language.
6. **Owner MFA.**
   - Two endpoints: `setup-mfa` and `verify-mfa`.
   - Uses `Shared/Extensions/TotpHelper.cs`.
   - Owner secrets are encrypted with ASP.NET Data Protection.
7. **Seed data.** Lookups and roles are seeded with `HasData`, so a new database works immediately. CompetitionHub seeds by hand.
8. **Migrations in Development.** The API also migrates in Development. CompetitionHub only migrates outside Development.
9. **Packages.**
   - Dropped from the back-end:
     - `System.DirectoryServices.AccountManagement` (Active Directory sign-in, not used)
     - the AWS NLog target
   - Added to the back-end:
     - `System.IdentityModel.Tokens.Jwt` (CompetitionHub got it indirectly from the AD package)
     - `Microsoft.AspNetCore.DataProtection.Abstractions`
   - Front-end UI kit is the original SmartProcure one: `@angular/material`, `@angular/cdk`, `material-symbols`, `qrcode`. Bootstrap, PrimeNG and CompetitionHub's editor, slider, video and Excel packages are not used.
   - `.npmrc` sets `legacy-peer-deps`, because npm 10 fails to resolve vitest's peer dependencies without it.
10. **UI.** Every screen uses SmartProcure's original design: the Material theme and `sp-*` classes in `src/styles.scss` (taken from the original app and extended in the same style), the original shell (side navigation, top bar with organization name, language switch and account menu), the original sign-in, sign-up and two-step setup wording. Inside, the same CompetitionHub mechanisms run underneath: `ToastService` (now a Material snack bar), the confirm dialog component (now a Material dialog), the spinner interceptor (now a thin progress bar).

## Known limits (each has a prompt in docs/PROMPT-LIBRARY.md)

- There is no forgot-password flow, and owners have no MFA recovery codes yet.
- Tokens last 60 minutes and have no refresh (the CompetitionHub pattern). A deactivated user keeps access until the token expires.
- Trials don't suspend automatically yet.
- Document numbers come from the last number plus one. If two documents are saved at the same moment, the unique index rejects one and the user sees an error and saves again.
- Stock balances carry a row version. If two postings to the same balance collide, one fails instead of silently overwriting the other.
