---
name: "Adjust Catalog UX"
description: "Apply the Products catalog width and audit presentation pattern to the other catalog screens."
argument-hint: "Optional catalog subset or additional constraints"
agent: "agent"
---
Apply the same catalog UX improvements established for Products to the other catalog screens in this workspace.

Reference implementation:
- `ComdisAI/Views/Products/Index.cshtml`
- `ComdisAI/Views/Products/Create.cshtml`
- `ComdisAI/Views/Products/Edit.cshtml`
- `ComdisAI/Controllers/ProductsController.cs`
- `ComdisAI/ViewModels/Products/ProductsIndexViewModel.cs`
- `ComdisAI.Tests/ProductDictionaryTests.cs`

## Scope
Target these catalog controllers and views:
- Banks
- Customers
- Product Categories
- Products
- Statuses
- Suppliers
- Taxes
- Units of Measure

Products is already the reference implementation. Reconcile any differences rather than duplicating existing work. Exclude Actions, Roles, Users, logs, reports, payments, orders, and other administrative or transactional screens.

If catalog-specific form behavior differs, preserve it and make only the UX changes described below.

## Required changes
1. Set `ViewData["FullWidth"] = true` on each targeted catalog `Index`, `Create`, and `Edit` view so the shared layout uses the full-width `container-fluid px-4` container.
2. Keep each catalog index table responsive with Bootstrap's `table-responsive` wrapper and prevent action buttons from wrapping unexpectedly with `text-nowrap`.
3. Add audit information to every catalog index row:
   - Created by and creation date/time.
   - Updated by and last update date/time.
   - Resolve numeric actor IDs to the corresponding user's full name in a single no-tracking query with `IgnoreQueryFilters`, so soft-deleted users remain recognizable.
   - Preserve nonnumeric actor values such as `system`, and preserve unresolved IDs when no user record can be found.
   - Display `Unknown` for an empty actor and `Not available` for a default timestamp.
4. Store the actor-ID-to-name map in the catalog index view model. Use a read-only dictionary and preserve the catalog's existing model fields and behavior.
5. Render valid audit timestamps as semantic `<time>` elements with an ISO 8601 UTC `datetime` value and `data-client-time`. Reuse the shared formatter in `ComdisAI/wwwroot/js/site.js` so the visible timestamp is converted to the browser's timezone and locale, with the timezone shown.
6. Keep a server-rendered UTC timestamp as the fallback when client-side JavaScript is unavailable.
7. Preserve existing search, ordering, active/soft-deleted entity filters, permissions, validation, create/edit/delete routes, and action buttons. Do not redesign forms or change authorization behavior.
8. Do not alter audit storage, `AppDbContext.ApplyAuditFields`, database migrations, or entity schemas. The existing `AuditableEntity` fields are authoritative.

## Implementation approach
- Inspect each catalog's controller, index view model, index view, and existing tests before editing it.
- Follow the Products implementation and the local conventions of each catalog.
- Avoid shared abstractions unless several catalogs have identical code that clearly benefits from one without changing unrelated screens.
- If a catalog does not currently have an index view model, add one only when needed to carry the actor-name map cleanly; otherwise follow the existing view-data/model contract.
- Add focused coverage for actor-name resolution, soft-deleted users, and unresolved/system actors. Extend existing catalog dictionary tests rather than creating broad integration fixtures.

## Verification
1. Run focused tests for every touched catalog and the existing Products tests.
2. Run `dotnet build ComdisAI/ComdisAI.csproj` and resolve all new compile or Razor errors.
3. In the running app, inspect each catalog Index, Create, and Edit page at desktop and mobile widths.
4. Confirm all three pages use a full-width container, forms remain readable, and wide index tables scroll inside `table-responsive` without overflowing the page.
5. Confirm creator and editor names resolve correctly, soft-deleted users remain identifiable, unresolved IDs and `system` remain visible, and timestamps display in the browser timezone with a timezone designation.
6. Test representative search, create, edit, and delete actions to ensure catalog behavior and permissions are unchanged.

Keep the final report concise and identify the touched catalogs, changed files, tests run, and any catalog-specific exceptions discovered during implementation.
