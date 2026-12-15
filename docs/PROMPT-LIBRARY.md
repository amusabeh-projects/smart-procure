# SmartProcure prompt library

Prompts for finishing and extending SmartProcure with an AI coding assistant, without drifting from its conventions. Paste **Prompt 0** first in every new session, then the prompt for the task. Replace everything in `<angle brackets>`.

---

## Prompt 0 — Ground rules (paste first, every session)

```
You are working on SmartProcure, a multi-tenant procurement and inventory app.
It follows one fixed structure. Before writing code, read one existing example of each
layer you will touch and copy its shape. Do not introduce new patterns,
packages, folders or abstractions.

Backend (.NET 9, EF Core 8, SQL Server), projects: SmartProcure.API, .Application, .Domain,
.Infrastructure, .Shared.
- Entities in Domain/Entities (lookups in Domain/Entities/Lookup), inherit BaseEntity.
  Tenant-owned entities implement ITenantEntity; master data also implements ISoftDelete.
  Never set or filter TenantId by hand: ApplicationDbContext filters and stamps it.
- DTOs in Domain/DTOs/<Name>DTOs. Filters use BaseFilter (Domain/DTOs/Common/BaseFilter.cs).
- Data access only through IUnitOfWork.<Name>Repository (add the repository to IUnitOfWork
  and UnitOfWork, and a DbSet to ApplicationDbContext). Save with _unitOfWork.SaveChangesAsync().
- Services in Application/Services/<Plural>/<Name>Service.cs with I<Name>Service in
  Application/Interfaces/<Plural>. They are registered automatically by name (…Service).
  Every method returns Response<T> with a message from _localizationService.GetLocalizedValue(
  TranslationKeysEnum.X). Add new keys to TranslationKeysEnum AND to both
  API/Localization/en-US.json and ar-SA.json.
- Mapping with Mapster in Application/Mapping/SystemMappingProfile.cs (.Adapt<T>()).
  Map navigation names explicitly (.Map(dest => dest.XName, src => src.X.Name)) and Ignore
  Id/CreatedAt/UpdatedAt on DTO → entity.
- Controllers inherit ApiController, one line per action: => HandleResponse(await _service.X()).
  Use [Authorize(Roles = RoleNames.X)] with constants from Shared/Enums/RoleNames.cs.
- Status changes go through PUT update-status with UpdateStatusDTO.
- Email: templates in appsettings.json "EmailContext", EmailTemplateHelper.ReplacePlaceholders,
  IEmailService.SendAsync inside try/catch.
- After model changes: dotnet ef migrations add <Name> --project SmartProcure.Infrastructure
  --startup-project SmartProcure.API

Frontend (Angular 21, standalone, Angular Material 3 — the original SmartProcure look):
- Pages in src/app/pages/admin/<plural>/ (list) with <singular>-form/ and <singular>-details/
  subfolders, each a .ts/.html/.css triplet. Template-driven forms ([(ngModel)], model: any).
- Services in src/app/services extend BaseService, use environment.baseUrl + APIRoutes
  constants and return ApiResponse<T>. Models in src/app/models/<entity>/.
- Look and feel: only Angular Material components (mat-form-field, mat-select, mat-table,
  mat-paginator, mat-card appearance="outlined", mat-flat-button / mat-button, mat-icon with
  Material Symbols names, mat-menu for row actions) and the sp-* classes in src/styles.scss
  (sp-page, sp-page-header, sp-row, sp-table-wrap, sp-status good|pending|attention|bad,
  sp-form-error, sp-form-actions, sp-dl, sp-code). Colours come only from --mat-sys-* tokens.
  No other UI library, no hard-coded colours or fonts.
- Lists look like pages/admin/purchase-orders: header with h1 + mat-flat-button, a sp-row of
  filters, a mat-table inside sp-table-wrap, mat-paginator. Forms look like
  purchase-order-form: an outlined mat-card, errors in a sp-form-error paragraph.
- Confirmations open shared/components/confirm-dialog with MatDialog; messages go through
  ToastService (snack bar).
- Every visible text uses the translate pipe with a key that exists in BOTH
  src/app/shared/i18n/en.ts and ar.ts (npm test fails otherwise). Arabic is right-to-left:
  use logical CSS properties (margin-inline-start, padding-inline, inset-inline), never left/right.
- Routes in app.routes.ts under the 'admin' parent; restrict with roleGuard + data.roles.
  Add the menu item in layout/admin/sidebar/sidebar.ts (NAV) with the same roles.

Finish with: dotnet build, npm test, npx ng build. List every file you changed.
```

---

## 1. Add a master-data module (simple CRUD list)

```
Add a new master-data module "<Name>" (plural "<Plural>", route "<kebab-plural>") with fields:
<Field: type, required?, max length / lookup>.
Copy the Warehouse module exactly, layer by layer:
Domain/Entities/Warehouse.cs, Domain/DTOs/WarehouseDTOs, Application/Interfaces/Warehouses,
Application/Services/Warehouses, API/Controllers/WarehouseController.cs, the Warehouse lines in
IUnitOfWork/UnitOfWork/ApplicationDbContext (DbSet, max lengths, unique (TenantId, Code) index
filtered on [IsDeleted] = 0), SystemMappingProfile, LookupType + LookupService (if it needs a
dropdown), front-end models/warehouse, services/warehouse.service.ts, pages/admin/warehouses
(list + warehouse-form), route, sidebar item, i18n keys (<name>.title/add/edit and fields.*). Who can manage it: <roles>. Then add the migration.
```

## 2. Add a field to an existing entity

```
Add "<Field>" (<type>, <required?>, <max length>) to <Entity>.
Change: the entity, its DTO, the max length in ApplicationDbContext if it's a string, the
service's search predicate if it should be searchable, SystemMappingProfile if it's a
navigation, the front-end model, the form (same input style as the neighbouring fields),
the list column if useful, fields.<field> in en.ts and ar.ts. Add a migration.
```

## 3. Add a global lookup list

```
Add a global lookup "<Name>" with rows: <Id, English, Arabic>.
Follow Domain/Entities/Lookup/PaymentTerm.cs: entity (Id, Name, NameAr), DbSet, HasData rows in
the "#region Seed" block of ApplicationDbContext, repository in IUnitOfWork/UnitOfWork, a value
in LookupType (next free number below 20), a case + method in LookupService using Localize(...),
the same number in front-end models/enum/lookup-type-enum.ts. Add a migration.
```

## 4. Add a document with lines and a status workflow

```
Add a new document "<Name>" (number prefix "<PREFIX>") with header fields <...>, lines <...>
and statuses <Id Name list> with these transitions and who may do them: <...>.
Copy PurchaseOrder end to end: entity + line entity (cascade delete header → lines only),
unique (TenantId, Number) index, DocumentNumber.Next(...) at creation, Create/Update only in
Draft (replace all lines), Delete only in Draft, PUT update-status with an allowed-transition
switch that returns TranslationKeysEnum.InvalidStatusTransition, DTOs, mapping, controller,
front-end list/form/details pages copied from purchase-orders, routes, sidebar, i18n.
If it changes stock, call IStockService.Post(...) inside the same transaction and never write
StockBalances/StockTransactions directly.
```

## 5. Forgot password / reset by email

```
Add "Forgot password" to the login page .
Backend: a PasswordResetToken entity (UserId, TokenHash = SHA-256 of a random 32-byte token,
ExpiresAt 1 hour, UsedAt), not tenant-filtered, read with ignoreQueryFilter where needed.
Endpoints on AuthenticationController, [AllowAnonymous]: POST forgot-password { email } (always
returns success, never reveals whether the email exists; emails a link
{ClientUrl}/reset-password?token=...) and POST reset-password { token, newPassword } (10+ chars,
marks the token used, invalidates older tokens). Email template in EmailContext:User:PasswordReset.
Frontend: a "Forgot password?" link and page under the public card layout, and a reset-password page.
```

## 6. Owner MFA recovery codes and MFA reset

```
Owners currently have no way back in if they lose their phone. Add 10 one-time recovery codes:
generate them when MFA is first verified (show once in the login page's setup step, store only
SHA-256 hashes on a new MfaRecoveryCode entity), accept a recovery code in verify-mfa instead of
the 6-digit code, and add "Regenerate recovery codes" to the profile page (needs the current
password). Also add PUT user/{id}/reset-mfa for the Owner to reset another Admin's MFA if Admins
are later required to use MFA.
```

## 7. Approval limits (multi-step approval)

```
Requests above an amount need a second approval. Add organization settings ApprovalLimit
(decimal) and SecondApproverRoleId. When an Approver approves a request whose EstimatedTotal is
above the limit, move it to a new status "Pending Final Approval" (add the lookup row and enum
value) instead of Approved; only the second approver role (or the Owner) can approve from there.
Keep everything in PurchaseRequestService.UpdateStatus and show the right buttons on the
details page.
```

## 8. Trial expiry and suspension

```
Organizations start as Trial with TrialEndsAt. Add a hosted background service in the API
(BackgroundService, runs every hour) that sets StatusId = Suspended for Trial organizations past
TrialEndsAt. Login already blocks suspended organizations. Also make every request from a
suspended organization fail: add a check in a small middleware after UseAuthentication that
reads TenantId from the token and returns 403 with TranslationKeysEnum.OrganizationSuspended
(cache the status for 1 minute).
```

## 9. Revoke access immediately when a user is deactivated

```
Tokens live 60 minutes, so a deactivated user keeps access until expiry. Add a SecurityStamp
(Guid) to User, put it in the JWT as a claim, change it when the user is deactivated, their role
changes or their password changes, and validate it in JwtBearerEvents.OnTokenValidated
(cache per user for 1 minute). Fail with 401 so the front-end signs out.
```

## 10. Excel export for any list

```
Add "Export to Excel" to the <Name> list page. Backend: GET <route>/export with the same
BaseFilter, no paging, returns an .xlsx file built with ClosedXML (add the package to
SmartProcure.Application only). Columns = the list's columns, headers in the request language.
Frontend: a button next to Create that downloads the blob like FileService.download.
```

## 11. Stock transfer between warehouses

```
Add a Stock Transfer document (prefix "TRF"): from warehouse, to warehouse, lines (product,
quantity), statuses Draft → Posted. Posting calls IStockService.Post twice per line (negative in
the source, positive in the destination) with two new transaction types "Transfer Out" and
"Transfer In" (add lookup rows + enum values), in one transaction, refused if the source would go
negative. Follow prompt 4 for the rest.
```

## 12. Supplier quotations (RFQ)

```
Before ordering, purchasers collect prices. Add Quotation: linked to an Approved purchase request,
one supplier, lines with unit price and lead time, status Draft/Received/Selected/Rejected.
Selecting a quotation creates the purchase order prefilled from it (like
PurchaseOrderService.CreateFromRequest) and marks the others Rejected. Follow prompt 4.
```

## 13. Notify approvers when a request is submitted

```
When a request moves to Submitted, email every active user in the organization with role Owner,
Admin or Approver (except the requester): template EmailContext:PurchaseRequest:Submitted with
{Number}, {RequesterName}, {EstimatedTotal}, {Link}. Send inside try/catch after SaveChangesAsync,
same as SendDecisionEmail.
```

## 14. Change the look only (UI design work)

```
Restyle <page or area> to <describe the design>. Change only .html/.css files, the sp-* classes
and the theme in src/styles.scss (mat.theme colours, typography, density). Do not change services, models, routes or component logic. Keep every text on the
translate pipe and check the page in Arabic (right-to-left) as well as English.
```

## 15. Deploy to IIS

```
Prepare SmartProcure for IIS on Windows Server: publish the API (dotnet publish -c Release),
set ConnectionStrings:DefaultConnection, Jwt:Secret (64 random characters), DiskStoragePath,
ClientUrl and Email in appsettings.Production.json or environment variables, keep Data Protection
keys in a folder that survives restarts (AddDataProtection().PersistKeysToFileSystem(...)) or owner
MFA secrets become unreadable, restrict CORS to the front-end origin, build the front-end with
npx ng build (set environment.prod.ts baseUrl), and add the web.config rewrite rule for Angular routes.
```
