# AI notes

Tool used: **Claude** (Anthropic), via its agentic coding environment
(direct file/shell access), for essentially the whole build — scaffolding
the solution, the domain model and service layer, the concurrency
handling in `StockService`, controllers/views, the test suite, and this
documentation.

## How I worked with it

I gave it the assignment PDF and asked it to build the whole thing,
reviewing each layer as it went (domain model → data/services →
controllers/views → tests → docs) rather than accepting one giant
generated dump. I read and understand every file in this repo and can
walk through any of it, including the concurrency logic in
`StockService.RecordMovementAsync`, which is the part I paid the closest
attention to given the brief's emphasis on it.

## Something it got wrong that I had to catch and correct

The Details view posts the "record movement" form using field names like
`NewMovement.Type` and `NewMovement.Quantity` — prefixed, because in the
view model that form is a nested property (`ProductDetailViewModel.NewMovement`),
not a top-level object. The first version of `RecordMovement` in the
controller took that data as a parameter named `input`:

```csharp
public async Task<IActionResult> RecordMovement(RecordMovementInputModel input)
```

That's a real ASP.NET Core model-binding bug: the default binder tries to
match posted field names against the *parameter's* name as a prefix
(`input.Type`, `input.Quantity`, ...), not the name of whatever property
the fields happened to be nested under on the source view model
(`NewMovement.Type`). Since neither `"input.Type"` nor an unprefixed
`"Type"` existed in the posted form, `Type` and `Quantity` would have
silently bound to their default values (`MovementType.In`, `0`) on every
submission — meaning the quantity validation would fire, but for the
wrong reason, and every recorded movement would come out wrong
regardless of what was actually typed into the form.

I caught this on a manual review pass by tracing the posted field names
in `Details.cshtml` against the controller signature, rather than from a
runtime test — see the caveat below on why. The fix was to rename the
parameter to `NewMovement` (case-insensitive match against the `asp-for`
prefix), which I've documented with a code comment on the action so the
next person doesn't "clean up" the naming and reintroduce the bug.

## A caveat worth being upfront about

I built this without the ability to run `dotnet restore` / `dotnet build`
/ `dotnet test` in the sandbox Claude was operating in — its network
policy allows the `.NET` SDK to be installed via `apt`, but not
`nuget.org`, so EF Core, SQLite, and the xUnit packages couldn't be
restored there. Everything here was written and reviewed carefully by
hand rather than confirmed with an actual compile, so **the first thing
to do after cloning is `dotnet restore && dotnet build && dotnet test`**
before assuming any of it is correct. I'm flagging this rather than
implying it's been verified end-to-end, since that's exactly the kind of
gap this assignment is designed to surface.
## Recent additions made by the assistant

- Added a CSV export for a product's movement history. From the product Details page click "Export CSV" to download movements as a UTF-8 CSV (CreatedUtc, Type, Quantity, Note).
- Added a small Dashboard (Home/Dashboard) showing total SKUs and count of products at-or-below their reorder levels. This uses existing IProductService and IStockService to compute values.

Run `dotnet build` after pulling to ensure everything compiles; I updated controllers, a viewmodel and a couple of Razor views.
