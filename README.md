# Inventory & Stock Movements

A small ASP.NET Core MVC module for tracking products and stock levels,
where **current stock is never edited directly** — it's always derived
from an append-only log of stock movements.

Built for the DevExcel .NET Developer practical assignment. Stretch goals
were intentionally skipped for this submission to keep the core solid —
see "What I'd do next" below.

## Tech stack

- .NET 10, C# 13
- ASP.NET Core MVC (server-rendered Razor views, Bootstrap — vendored
  locally by the template, no CDN dependency)
- EF Core 10 + SQLite
- xUnit for tests

## Running it

```bash
git clone <this-repo>
cd InventoryModule
dotnet restore
dotnet run --project src/InventoryModule.Web
```

Then open the URL printed in the console (typically
`https://localhost:5xxx` or `http://localhost:5xxx`).

No manual database setup is required. On first run, the app creates a
SQLite file (`inventory.db`, in the working directory) via
`EnsureCreated()` and seeds it with a few sample products and movements
(see `Data/DbInitializer.cs`) — including one at zero stock and one
deactivated product, so all three screens have something interesting to
show immediately.

To start from a clean slate, just delete `src/InventoryModule.Web/inventory.db`
and re-run.

### Running the tests

```bash
dotnet test
```

Tests use a real, file-backed SQLite database per test (not EF's
InMemory provider) so the concurrency-critical code path in
`StockService` is actually exercised, not bypassed.

## What's implemented

- **Product list** — SKU, name, current stock, reorder level; low-stock
  badge for anything at or below its reorder level; text search over SKU
  and name.
- **Product detail** — info, current stock, chronological movement
  history, and a form to record a movement (In/Out, quantity, note).
- **Create / edit product** — server-side validated; friendly duplicate
  SKU error, never a raw exception.
- **The stock rule** — an Out movement can never take stock below zero,
  enforced correctly under concurrency (see below).
- **Soft deactivate** instead of hard delete, with a Reactivate action.
- Unit tests around stock calculation and the "can't go below zero" rule,
  including a concurrency test.
 - **CSV export** — on a product's Details page there's an "Export CSV" button that downloads the product's movement history as a UTF-8 CSV file (columns: CreatedUtc, Type, Quantity, Note).
 - **Tiny dashboard** — a new Dashboard page (Home/Dashboard) shows total SKUs and how many products are at or below their reorder level.

## The concurrency rule — how it's enforced

This was the part of the brief that mattered most ("the single most
informative part of the exercise"), so here's the reasoning in full.

The naive approach — read current stock, check it's enough, then insert
the movement — has an obvious race: two "Out" requests can both read
"5 in stock", both decide that's enough, and both write, leaving stock at
a negative number.

`StockService.RecordMovementAsync` closes this by taking SQLite's write
lock **before** reading stock, not after:

- SQLite only ever allows one writer at a time.
- A plain `BEGIN` transaction is *deferred* — it doesn't actually acquire
  the write lock until the first write statement runs. That's too late:
  the stock check already happened by then.
- `BEGIN IMMEDIATE` acquires the write lock straight away. If a second
  request tries to do the same thing concurrently, it blocks at
  `BEGIN IMMEDIATE` until the first transaction commits or rolls back —
  so it always sees up-to-date stock by the time it does its own check.

EF Core's automatic per-`SaveChanges` transaction is turned off for the
duration (`AutoTransactionBehavior.Never`) so it doesn't try to nest a
second `BEGIN` inside the one already open on the connection; the raw
transaction is committed or rolled back explicitly instead.

This is verified by
`StockServiceTests.RecordMovement_TwoConcurrentOutRequests_OnlyOneSucceeds_StockNeverGoesNegative`,
which fires two real, independent `DbContext`/connections at the same
product simultaneously (10 in stock, two requests for 8 each) and asserts
exactly one wins and stock never goes negative.

If the target database were SQL Server or Postgres instead of SQLite,
the equivalent would be a `SELECT ... WITH (UPDLOCK, HOLDLOCK)` /
`SELECT ... FOR UPDATE` inside a transaction rather than `BEGIN IMMEDIATE`
— the code takes that path automatically (a `Serializable`-isolation
transaction) when the configured provider isn't SQLite, though only the
SQLite path has been exercised here since that's what the app ships with.

## Assumptions

- **EF Core migrations vs. a seed script.** The brief allows either. I
  used `EnsureCreated()` + a code-based seeder (`DbInitializer`) rather
  than checked-in migration files. This was a pragmatic call made
  without the ability to run `dotnet ef migrations add` and verify the
  output in the environment I built this in (more in `AI_NOTES.md`) —
  with more time I'd switch to real migrations, since they're the better
  answer for anything beyond a single-developer demo (they give you a
  reviewable, incremental schema history and a safe path to evolve a
  production database).
- **SKU uniqueness is case-sensitive.** SQLite's default text comparison
  is case-sensitive, so `"abc-123"` and `"ABC-123"` are currently treated
  as different SKUs. Real-world SKUs are usually meant to be
  case-insensitive identifiers; I'd add a `COLLATE NOCASE` (or a
  normalized/uppercased shadow column with the unique index on that) if
  this went further.
- **Soft deactivate, not hard delete**, for removing a product — movements
  reference a product by foreign key, and an audit trail that can lose
  its subject on delete isn't much of an audit trail. Deactivated
  products are hidden from the default catalog view but keep their full
  history and can be reactivated.

  Note on SKUs and deactivation: SKUs are treated as globally unique and are reserved even when a product is deactivated. Creating a new product with the same SKU will be rejected by the application and the database. If you need that SKU again, reactivate the original product via the Details screen rather than creating a new product with the same SKU. This preserves auditability and prevents movement-history collisions.
- **Movements are immutable** — there's no edit/delete on a stock
  movement, by design. Correcting a mistake means recording a
  compensating movement, which keeps the ledger honest. (Not explicitly
  asked for, but implied by "stock is never edited directly" — the same
  principle should apply to the entries that derive it.)
- Quantities are validated as positive integers both client-side
  (unobtrusive validation) and server-side (the source of truth).

## What I'd do next

Roughly in priority order:

1. **Real EF Core migrations** in place of `EnsureCreated()`.
2. **Case-insensitive SKU uniqueness** (`COLLATE NOCASE` or a normalized
   column).
3. Pagination/sorting on the product list once the catalog grows past a
   page.
4. A small integration test hitting the controllers end-to-end
   (`WebApplicationFactory`), on top of the current service-layer unit
   tests.
5. Structured logging around stock movements (who/when/what), which is
   the natural next step after "audit trail" once there's a real user
   model.

## Project layout

```
src/InventoryModule.Web/
  Models/          Product, StockMovement, MovementType
  Data/            InventoryDbContext, DbInitializer (seed data)
  Services/        IProductService / ProductService, IStockService / StockService
  Exceptions/      DomainException hierarchy (friendly errors)
  ViewModels/      Screen-specific view models
  Controllers/      ProductsController, HomeController (error/404 pages)
  Views/
tests/InventoryModule.Tests/
  StockServiceTests.cs      stock calc, the below-zero rule, concurrency
  ProductServiceTests.cs    duplicate SKU, update, soft deactivate
  SqliteTestDatabase.cs     file-backed SQLite test fixture
```
