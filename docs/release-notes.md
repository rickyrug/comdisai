# Release Notes

## Unreleased — Security Catalog Audit UX

### Changed
- Actions, Roles, and Users indexes now show creator/updater names with semantic client-local audit times and UTC server fallbacks.
- Security catalog tables are responsive, and Index, Create, and Edit screens use the full-width layout while preserving existing permissions, forms, assignment rules, and filtering.
- Users Index renders Last Login as semantic client-local time and retains `Never` for accounts without a login.

## Unreleased — Actions Authorization Hardening

### Security
- Required authorization actions are now persisted as system actions. Their codes cannot be changed and their deletion returns HTTP `409 Conflict` through both controller and data-context guards.
- Action Edit and Delete ID lookups now honor logical-delete filters, and custom-action uniqueness races no longer leave failed entities contaminating the tracked request context.
- The Actions UI renders system codes read-only, hides their Delete controls, and confirms custom-action deletion.

### Migration
- Apply the `SystemActionClassification` EF Core migration before startup. It adds `Action.IsSystem` and backfills all application-required authorization codes; the migration is not applied automatically.

## Unreleased — Price List Product Reassignment

### Fixed
- Customer and supplier price-list edits now persist a newly selected product while retaining required product validation and audit history.

## Unreleased — Purchase Reports

### Added
- Purchase Reports under Procurement, protected by the dedicated `VIEW_PURCHASE_REPORT` action.
- Inclusive expected-supply-date reporting with purchase-order status filtering, detail rows, period totals, and summaries by status.
- Runtime authorization-action seeding and focused report coverage; no database migration is required.

## Unreleased — Paid Sales Orders

- Fully allocated sales orders become Paid, with delivery tracked separately and reopened balances restoring the prior fulfillment state.
- Apply the `SalesOrderDeliveryState` migration before startup; existing eligible orders are backfilled. Review pre-existing Paid orders with unknown delivery history as described in the sales-order specification.

## Unreleased — Status Dictionary

### Added
- Audited Status dictionary with required Entity (maximum 20 characters) and Name (maximum 255 characters), unique case-insensitively per entity.
- Status list, create, edit, and logical delete screens under Catalogs → Configuration → Status, with role-based authorization.
- `StatusDictionary` EF Core migration (not applied automatically).

## Unreleased — Tax Dictionary

### Added
- Audited Tax dictionary with required name (maximum 255 characters) and decimal value (18,4).
- Case-insensitive unique Tax names, logical deletion, and role-based authorization.
- Tax list, create, edit, and delete screens under Catalogs → Configuration → Tax.
- `TaxDictionary` EF Core migration (not applied automatically).

## Unreleased — Product Category on Products

### Added
- Required product category (FK to `ProductCategories`, column `ProductCategory`) on products, selectable in the form, shown and searchable in the listing.
- `ProductCategoryOnProducts` EF Core migration (not applied automatically; assumes the Products table is empty). Apply with `dotnet ef database update --project ComdisAI`.

### Changed
- Product code is now `{category prefix}{number}`: the user enters 1–4 digits, left-padded with zeros to 4 (e.g. prefix `A` + `7` = `A0007`). The unique code check applies to the final code; changing the category or number recomputes it.

## Unreleased — Product Category Dictionary

### Added
- Audited product category dictionary with required name (maximum 255 characters) and one-character prefix.
- Case-insensitive unique names and prefixes, logical deletion, and role-based authorization.
- `ProductCategoryDictionary` EF Core migration (not applied automatically).

## Unreleased — Products Dictionary

### Added
- Product dictionary MVC screens with searchable listing, create, edit, and logical delete.
- Required product name (maximum 255 characters), case-insensitive unique five-character product code (shorter input is left-padded with zeros), and required unit-of-measure relationship.
- Product audit and logical-delete metadata, active-product query filtering, and authorization actions/navigation.
- `ProductsDictionary` EF Core migration (not applied automatically).

## Unreleased — Application Menu

### Changed
- Kept the existing Catalogs hierarchy unchanged and regrouped transaction navigation into Sales and Procurement dropdowns.
- Sales now contains Sales Orders, Sales Reports, and Customer Payments; Procurement contains Purchase Orders and Supplier Payments.
- Navigation destinations and their parent menus are shown according to the selected active role's view permissions.
- Kept existing controller routes, responsive navigation, and account and role controls unchanged.

## Unreleased — Authorization Layer

### Added
- Authenticated-by-default access for application routes, with action-code authorization on each protected controller endpoint.
- Active-role selection and role switching; permissions are evaluated only from the selected, currently assigned, non-deleted role.
- Access-denied page and navigation links filtered to the active role's grants.
- Idempotent bootstrap of the initial administrator, role, and authorization actions using a hashed password.

### Notes
- Apply EF Core migrations before first startup. Configure `BootstrapAdmin:InitialPassword` through a secret provider (for example, the `BootstrapAdmin__InitialPassword` environment variable); optionally set `BootstrapAdmin:Email`. The initial password is only used when creating the admin account and is not reset on subsequent starts.
- The admin bootstrap seeds missing authorization actions and assignments but fails startup if a required admin account, role, or action has been logically deleted; restore it before restarting.
- No migration is required for this layer.

## Unreleased — Actions Dictionary

### Added
- Actions dictionary MVC screen with list, create, edit, and logical delete.
- Required action code (maximum 50 characters) and description (maximum 255 characters); codes are trimmed and unique without regard to case, and remain reserved after logical deletion.
- Action audit metadata, query filtering for deleted actions, and an EF Core migration (not applied automatically).

## Unreleased — Authentication Layer

### Added
- Database-backed user dictionary with create, edit, list, logical delete, and manual password reset.
- Cookie-based sign-in and sign-out, with hashed passwords and a UTC last-login timestamp.
- Case-insensitive unique email addresses, shared audit metadata, and logical-delete query filtering.
- `AuthenticationLayer` EF Core migration (not applied automatically).

### Notes
- Authentication does not yet restrict access to application or user-management routes; authorization is deferred to a later layer.
- Apply migrations with `dotnet ef database update` before using the user dictionary.

## Unreleased — Bank Dictionary

### Added
- Bank dictionary MVC screen with list, create, edit, and logical delete.
- Required Bank name (maximum 255 characters), trimmed on write and unique without regard to case. A deleted Bank's name remains reserved.
- Bank audit metadata and EF Core migration, reusing the shared audit/save pipeline.

## Unreleased — UOM Dictionary

### Added
- UOM dictionary MVC screen with list, create, edit, and logical delete.
- Required UOM name (maximum 255 characters), trimmed on write and unique without regard to case. A deleted UOM's name remains reserved.
- UOM audit metadata and migration, reusing the shared audit/save pipeline.

## Earlier — Customer Dictionary and Audit Fields

### Added
- Customer dictionary MVC screen with list, create, edit, and logical delete.
- Customer fields from `docs/CustomerDictionary/spec.md`: required name, address, and RFC with the specified length limits.
- Shared `CreatedAtUtc`, `CreatedBy`, `UpdatedAtUtc`, and `UpdatedBy` fields on Customer, Product, and Order.
- Automatic audit stamping in `AppDbContext`, using the authenticated `NameIdentifier` claim or `system` when unavailable.
- Customer deletion metadata (`IsDeleted`, `DeletedAtUtc`, `DeletedBy`) and a global query filter that hides logically deleted customers.
- `CustomerDictionaryAndAudit` EF Core migration, including a legacy-data backfill for existing products and orders.

## Earlier — Repository & Unit of Work

### Added
- `IGenericRepository<T>` / `GenericRepository<T>` (`Repositories/`): `GetByIdAsync`, `GetAllAsync`, `AddAsync`, `Update`, `Delete`. Async methods accept a `CancellationToken`.
- `IUnitOfWork` / `UnitOfWork`: lazily created, cached repositories via `Repository<T>()`, `SaveChangesAsync(CancellationToken)` as the single commit point, and `IAsyncDisposable` to dispose the `DbContext`.
- `AppDbContext` (`Data/`) using SQLite, with `Product` and `Order` sample entities (`Models/`).
- `OrdersController`: example that creates an order and decrements product stock in one atomic `SaveChangesAsync` call.
- `DefaultConnection` connection string in `appsettings.json` (`Data Source=comdisai.db`).

### Changed
- `Program.cs` registers `AppDbContext` (SQLite), the open-generic `IGenericRepository<>`, and `IUnitOfWork` as scoped services.

### Notes
- Apply migrations with `dotnet ef database update` before using the database.
- `OrdersController.Index` has no view yet.
