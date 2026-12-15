# SmartProcure API

Every endpoint below is implemented in `back-end/SmartProcure.API/Controllers` (76 endpoints). Nothing here is planned-only.

## Conventions

- Base URL: `https://localhost:7061/api/v1` (http `5062`). Controller names become kebab-case routes (`PurchaseRequestController` → `/purchase-request`).
- Every response is `Response<T>`: `{ "result": T, "success": bool, "message": string, "errorList": [] }`. A business failure returns **400** with `success: false` and a translated `message`.
- Lists return `{ "count": n, "records": [...] }` and take `BaseFilter` from the query string (`pageNumber`, `pageSize`, `searchText`, and the filters listed per endpoint). `pageNumber`/`pageSize` default to 1/10.
- Auth: `Authorization: Bearer <token>` (JWT, 60 minutes). Claims: `nameid`, `email`, `unique_name`, `role`, `UserId`, `RoleId`, `TenantId`. No refresh token: the app signs out on 401.
- `Accept-Language: ar-SA` returns Arabic messages and Arabic lookup names; anything else returns English.
- Multi-tenancy: the organization always comes from the token's `TenantId`. Nobody sends a tenant id; another organization's record is simply not found (404/`NotFound`).
- Roles: 1 Owner, 2 Admin, 3 Purchaser, 4 Approver, 5 Storekeeper, 6 Requester. A wrong role returns **403**.

## Authentication

| Method | Route | Who | Body / query | Notes |
|---|---|---|---|---|
| POST | `/api/v1/authentication` | Anyone (no token) | `LoginDto loginDto` | Sign in with email + password. Non-owners get `token`. Owners get `requiresMfa` or `requiresMfaSetup` plus a 5-minute `mfaToken` instead. |
| POST | `/api/v1/authentication/register` | Anyone (no token) | `RegisterDto registerDto` | Create an organization (14-day Free Trial) with its owner, a Main branch, a Main warehouse, a General category and 4 units. Returns `requiresMfaSetup` + `mfaToken`. |
| GET | `/api/v1/authentication/slug-available` | Anyone (no token) | `query: string slug` | `?slug=acme` → `true` when the organization address is valid and free. |
| POST | `/api/v1/authentication/setup-mfa` | Anyone (no token) | `MfaSetupRequestDto dto` | Body `{ mfaToken }`. Creates the owner's authenticator secret; returns `secret` and `otpAuthUri`. |
| POST | `/api/v1/authentication/verify-mfa` | Anyone (no token) | `MfaVerifyDto dto` | Body `{ mfaToken, code }`. Checks the 6-digit code (each code works once), turns MFA on the first time, returns the `token`. |

## Organization & users

| Method | Route | Who | Body / query | Notes |
|---|---|---|---|---|
| GET | `/api/v1/organization` | Any signed-in member | | Your organization with plan limits and current counts. |
| PUT | `/api/v1/organization` | Owner, Admin | `OrganizationDTO dto` | Name, Arabic name, legal name, tax number, contact, country, currency, industry, time zone, default language. Slug, plan and status are not changeable here. |
| PUT | `/api/v1/organization/complete-setup` | Owner, Admin | | Marks onboarding done (users then land on the dashboard). |
| GET | `/api/v1/user` | Owner, Admin | `query: BaseFilter baseFilter` | Filters: `searchText`, `roleId`, `statusId`, `branchId`. |
| GET | `/api/v1/user/{id}` | Owner, Admin | `int id` | One record. |
| POST | `/api/v1/user` | Owner, Admin | `UserDTO dto` | Needs `password` (10+ characters). The Owner role can't be given. Counts against the plan's user limit. Emails the credentials. |
| PUT | `/api/v1/user` | Owner, Admin | `UserDTO dto` | The owner keeps the Owner role and stays Active; only the owner edits the owner. `password` optional. |
| DELETE | `/api/v1/user/{id}` | Owner, Admin | `int id` | Deactivates the account (users are referenced by documents). Not for the owner or yourself. |
| GET | `/api/v1/user/profile` | Any signed-in member | | The signed-in user's profile. |
| PUT | `/api/v1/user/profile` | Any signed-in member | `ProfileDTO dto` | Full name, phone, preferred language. |
| PUT | `/api/v1/user/change-password` | Any signed-in member | `ChangePasswordDTO dto` | Body `{ currentPassword, newPassword }`. |

## Dashboard

| Method | Route | Who | Body / query | Notes |
|---|---|---|---|---|
| GET | `/api/v1/dashboard/summary` | Any signed-in member | | Counts for the home page: my open requests, awaiting approval, ready to order, open orders and value, low stock, active suppliers and products. |

## Lookups

| Method | Route | Who | Body / query | Notes |
|---|---|---|---|---|
| GET | `/api/v1/lookup-values/{lookupType}` | Anyone (no token) | `int lookupType` | Dropdown values `[{ id, value }]`; Arabic names when `Accept-Language: ar`. Types 1–14 are global lists, 20–27 are your organization's lists (empty without a token). See the table below. |

## Master data

| Method | Route | Who | Body / query | Notes |
|---|---|---|---|---|
| GET | `/api/v1/branch` | Any signed-in member | `query: BaseFilter baseFilter` | Paged list. Filters: `pageNumber`, `pageSize`, `searchText`, `isActive`. |
| GET | `/api/v1/branch/{id}` | Any signed-in member | `int id` | One record. |
| POST | `/api/v1/branch` | Owner, Admin | `BranchDTO dto` | Create. |
| PUT | `/api/v1/branch` | Owner, Admin | `BranchDTO dto` | Update (body includes `id`). |
| DELETE | `/api/v1/branch/{id}` | Owner, Admin | `int id` | Soft delete. |
| GET | `/api/v1/department` | Any signed-in member | `query: BaseFilter baseFilter` | Paged list. Filters: `pageNumber`, `pageSize`, `searchText`, `branchId`, `isActive`. |
| GET | `/api/v1/department/{id}` | Any signed-in member | `int id` | One record. |
| POST | `/api/v1/department` | Owner, Admin | `DepartmentDTO dto` | Create. |
| PUT | `/api/v1/department` | Owner, Admin | `DepartmentDTO dto` | Update (body includes `id`). |
| DELETE | `/api/v1/department/{id}` | Owner, Admin | `int id` | Soft delete. |
| GET | `/api/v1/product-category` | Any signed-in member | `query: BaseFilter baseFilter` | Paged list. Filters: `pageNumber`, `pageSize`, `searchText`, `isActive`. |
| GET | `/api/v1/product-category/{id}` | Any signed-in member | `int id` | One record. |
| POST | `/api/v1/product-category` | Owner, Admin, Purchaser | `ProductCategoryDTO dto` | Create. |
| PUT | `/api/v1/product-category` | Owner, Admin, Purchaser | `ProductCategoryDTO dto` | Update (body includes `id`). |
| DELETE | `/api/v1/product-category/{id}` | Owner, Admin, Purchaser | `int id` | Soft delete. |
| GET | `/api/v1/product` | Any signed-in member | `query: BaseFilter baseFilter` | Paged list. Filters: `pageNumber`, `pageSize`, `searchText`, `categoryId`, `isActive`. |
| GET | `/api/v1/product/{id}` | Any signed-in member | `int id` | One record. |
| POST | `/api/v1/product` | Owner, Admin, Purchaser | `ProductDTO dto` | Create. |
| PUT | `/api/v1/product` | Owner, Admin, Purchaser | `ProductDTO dto` | Update (body includes `id`). |
| DELETE | `/api/v1/product/{id}` | Owner, Admin, Purchaser | `int id` | Soft delete. |
| GET | `/api/v1/supplier` | Any signed-in member | `query: BaseFilter baseFilter` | Paged list. Filters: `pageNumber`, `pageSize`, `searchText`, `statusId`. |
| GET | `/api/v1/supplier/{id}` | Any signed-in member | `int id` | One record. |
| POST | `/api/v1/supplier` | Owner, Admin, Purchaser | `SupplierDTO dto` | Create. |
| PUT | `/api/v1/supplier` | Owner, Admin, Purchaser | `SupplierDTO dto` | Update (body includes `id`). |
| DELETE | `/api/v1/supplier/{id}` | Owner, Admin, Purchaser | `int id` | Soft delete. |
| GET | `/api/v1/unit-of-measure` | Any signed-in member | `query: BaseFilter baseFilter` | Paged list. Filters: `pageNumber`, `pageSize`, `searchText`, `isActive`. |
| GET | `/api/v1/unit-of-measure/{id}` | Any signed-in member | `int id` | One record. |
| POST | `/api/v1/unit-of-measure` | Owner, Admin, Purchaser | `UnitOfMeasureDTO dto` | Create. |
| PUT | `/api/v1/unit-of-measure` | Owner, Admin, Purchaser | `UnitOfMeasureDTO dto` | Update (body includes `id`). |
| DELETE | `/api/v1/unit-of-measure/{id}` | Owner, Admin, Purchaser | `int id` | Soft delete. |
| GET | `/api/v1/warehouse` | Any signed-in member | `query: BaseFilter baseFilter` | Paged list. Filters: `pageNumber`, `pageSize`, `searchText`, `branchId`, `isActive`. |
| GET | `/api/v1/warehouse/{id}` | Any signed-in member | `int id` | One record. |
| POST | `/api/v1/warehouse` | Owner, Admin | `WarehouseDTO dto` | Create. |
| PUT | `/api/v1/warehouse` | Owner, Admin | `WarehouseDTO dto` | Update (body includes `id`). |
| DELETE | `/api/v1/warehouse/{id}` | Owner, Admin | `int id` | Soft delete. |

## Purchase requests

| Method | Route | Who | Body / query | Notes |
|---|---|---|---|---|
| GET | `/api/v1/purchase-request` | Any signed-in member | `query: BaseFilter baseFilter` | Filters: `searchText`, `statusId`, `branchId`, `departmentId`, `fromDate`, `toDate`, `isMine`. Requesters only ever see their own. |
| GET | `/api/v1/purchase-request/{id}` | Any signed-in member | `int id` | One record. |
| POST | `/api/v1/purchase-request` | Any signed-in member | `form: PurchaseRequestDTO dto` | multipart/form-data: `branchId`, `departmentId`, `priorityId`, `requiredDate`, `justification`, `linesJson` (JSON array of `{productId, quantity, estimatedUnitPrice, notes}`), `files`. Creates a Draft `PR-000001`. |
| PUT | `/api/v1/purchase-request` | Any signed-in member | `form: PurchaseRequestDTO dto` | Same form plus `id` and `deletedAttachmentIds`. Draft or Rejected, by the requester or Owner/Admin. Replaces all lines. |
| DELETE | `/api/v1/purchase-request/{id}` | Any signed-in member | `int id` | Draft only, by the requester or Owner/Admin. Deletes its files. |
| PUT | `/api/v1/purchase-request/update-status` | Any signed-in member | `UpdateStatusDTO dto` | `statusId` 2 Submit (Draft/Rejected, requester or Owner/Admin) · 3 Approve / 4 Reject (Submitted; Owner, or Admin/Approver on someone else's request; reject needs `reason`; emails the requester) · 5 Cancel (Draft/Submitted/Approved). |

## Purchase orders

| Method | Route | Who | Body / query | Notes |
|---|---|---|---|---|
| GET | `/api/v1/purchase-order` | Owner, Admin, Purchaser, Storekeeper | `query: BaseFilter baseFilter` | Paged list. Filters: `pageNumber`, `pageSize`, `searchText`. |
| GET | `/api/v1/purchase-order/{id}` | Owner, Admin, Purchaser, Storekeeper | `int id` | One record. |
| GET | `/api/v1/purchase-order/from-request/{purchaseRequestId}` | Owner, Admin, Purchaser | `int purchaseRequestId` | A prefilled draft (not saved) from an Approved request: lines, branch warehouse, organization currency, last purchase prices. |
| POST | `/api/v1/purchase-order` | Owner, Admin, Purchaser | `PurchaseOrderDTO dto` | Creates a Draft `PO-000001`. With `purchaseRequestId` the request must be Approved and becomes Ordered. |
| PUT | `/api/v1/purchase-order` | Owner, Admin, Purchaser | `PurchaseOrderDTO dto` | Draft only. Replaces all lines. |
| DELETE | `/api/v1/purchase-order/{id}` | Owner, Admin, Purchaser | `int id` | Draft only. A linked request returns to Approved. |
| PUT | `/api/v1/purchase-order/update-status` | Owner, Admin, Purchaser | `UpdateStatusDTO dto` | `statusId` 2 Issue (Draft only; updates products' last purchase price) or 5 Cancel (Draft/Issued with nothing received; a linked request returns to Approved). `reason` optional. |

## Goods receipts

| Method | Route | Who | Body / query | Notes |
|---|---|---|---|---|
| GET | `/api/v1/goods-receipt` | Owner, Admin, Purchaser, Storekeeper | `query: BaseFilter baseFilter` | Paged list. Filters: `pageNumber`, `pageSize`, `searchText`. |
| GET | `/api/v1/goods-receipt/{id}` | Owner, Admin, Purchaser, Storekeeper | `int id` | One record. |
| POST | `/api/v1/goods-receipt` | Owner, Admin, Storekeeper | `GoodsReceiptDTO dto` | Body `{ purchaseOrderId, receivedAt, notes, lines: [{ purchaseOrderLineId, quantity }] }`. Order must be Issued or Partially Received; quantity ≤ remaining. Adds stock, updates received quantities, sets the order to Partially Received or Received. Creates `GRN-000001`. |

## Stock

| Method | Route | Who | Body / query | Notes |
|---|---|---|---|---|
| GET | `/api/v1/stock-adjustment` | Owner, Admin, Storekeeper | `query: BaseFilter baseFilter` | Paged list. Filters: `pageNumber`, `pageSize`, `searchText`. |
| GET | `/api/v1/stock-adjustment/{id}` | Owner, Admin, Storekeeper | `int id` | One record. |
| POST | `/api/v1/stock-adjustment` | Owner, Admin, Storekeeper | `StockAdjustmentDTO dto` | Body `{ warehouseId, reasonId, notes, lines: [{ productId, quantityChange }] }`. Positive adds, negative removes; refused if stock would go below zero. Creates `ADJ-000001`. |
| GET | `/api/v1/stock/balances` | Owner, Admin, Purchaser, Storekeeper | `query: BaseFilter baseFilter` | Filters: `warehouseId`, `productId`, `categoryId`, `isLowStock`, `searchText`. |
| GET | `/api/v1/stock/transactions` | Owner, Admin, Purchaser, Storekeeper | `query: BaseFilter baseFilter` | Filters: `warehouseId`, `productId`, `statusId` (= transaction type), `fromDate`, `toDate`, `searchText`. |

## Files

| Method | Route | Who | Body / query | Notes |
|---|---|---|---|---|
| GET | `/api/v1/file/download/{folderName}/{filename}` | Any signed-in member | `string filename, string? folderName = ""` | Downloads a purchase-request attachment of your organization (404 for anything else). |
| POST | `/api/v1/file/upload` | Any signed-in member | `form: FileUploadRequest request` | Generic upload. Not used by the SmartProcure screens. |

## Lookup types (`GET /lookup-values/{lookupType}`)

| Id | List | Scope |
|---|---|---|
| 1 | Roles | Global, seeded |
| 2 | UserStatuses | Global, seeded |
| 3 | TenantStatuses | Global, seeded |
| 4 | Industries | Global, seeded |
| 5 | Currencies | Global, seeded |
| 6 | Countries | Global, seeded |
| 7 | SubscriptionPlans | Global, seeded |
| 8 | RequestStatuses | Global, seeded |
| 9 | RequestPriorities | Global, seeded |
| 10 | PurchaseOrderStatuses | Global, seeded |
| 11 | PaymentTerms | Global, seeded |
| 12 | SupplierStatuses | Global, seeded |
| 13 | TransactionTypes | Global, seeded |
| 14 | AdjustmentReasons | Global, seeded |
| 20 | Branches | Your organization (active rows only) |
| 21 | Warehouses | Your organization (active rows only) |
| 22 | Departments | Your organization (active rows only) |
| 23 | ProductCategories | Your organization (active rows only) |
| 24 | UnitsOfMeasure | Your organization (active rows only) |
| 25 | Products | Your organization (active rows only) |
| 26 | Suppliers | Your organization (active rows only) |
| 27 | Users | Your organization (active rows only) |

## Status values

- Purchase request: 1 Draft, 2 Submitted, 3 Approved, 4 Rejected, 5 Cancelled, 6 Ordered.
- Purchase order: 1 Draft, 2 Issued, 3 Partially Received, 4 Received, 5 Cancelled.
- Stock transaction type: 1 Goods Receipt, 2 Adjustment In, 3 Adjustment Out.
- User: 1 Active, 2 Inactive. Organization: 1 Trial, 2 Active, 3 Suspended (suspended organizations can't sign in).
