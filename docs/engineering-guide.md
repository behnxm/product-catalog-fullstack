# Engineering Guide & Design Decisions

I wrote this guide for junior and mid-level engineers reading this repository to see *why* the code is structured the way it is. Every pattern here solves a concrete problem—and has real trade-offs. Below, each section breaks down the problem, how I implemented it in this codebase, and the common anti-pattern it avoids.

---

## 1. Why Clean Architecture (and When NOT to Over-Engineer It)

- **What problem it solves**: In growing codebases, database queries, HTTP status codes, and business rules tend to tangle together inside controllers or giant service classes. Once SQL details leak into business logic, changing a validation rule or unit-testing pricing logic requires spinning up a web server and a database.
- **How I implemented it here**: The backend separates [`ProductCatalog.Domain`](../backend/src/ProductCatalog.Domain/ProductCatalog.Domain.csproj) (zero external dependencies), [`ProductCatalog.Application`](../backend/src/ProductCatalog.Application/ProductCatalog.Application.csproj) (use-case orchestration), [`ProductCatalog.Infrastructure`](../backend/src/ProductCatalog.Infrastructure/ProductCatalog.Infrastructure.csproj) (EF Core + SQL Server), and [`ProductCatalog.Api`](../backend/src/ProductCatalog.Api/ProductCatalog.Api.csproj) (HTTP composition root).
- **Common mistake it avoids**: Putting EF Core `[Column]`/`[MaxLength]` attributes directly on domain entities or calling `DbContext` inside controllers.
- **Honest trade-off**: Clean Architecture introduces more files up front than a minimal API talking directly to `DbContext`. If you are building a tiny two-endpoint webhook, skip the extra layers. For a domain with hierarchical trees, nested option reconciliation, and pricing invariants, the payoff in clarity and isolation is well worth it.

---

## 2. Rich Domain Models vs. Anemic Models

- **What problem it solves**: Anemic models have public `{ get; set; }` on every property and leave all rules scattered across external services. Any caller can accidentally put an entity into an invalid state (like two defaults in a `SingleSelect` option group or a negative price).
- **How I implemented it here**:
  - Properties on [`Product.cs`](../backend/src/ProductCatalog.Domain/Entities/Product.cs), [`Category.cs`](../backend/src/ProductCatalog.Domain/Entities/Category.cs), [`ProductOptionGroup.cs`](../backend/src/ProductCatalog.Domain/Entities/ProductOptionGroup.cs), and [`ProductOption.cs`](../backend/src/ProductCatalog.Domain/Entities/ProductOption.cs) use `private set` (or `protected set` in `BaseEntity`).
  - `_optionGroups` and `_options` are private `List<T>` backing fields exposed only as `IReadOnlyCollection<T>`.
  - State changes go through explicit methods like `Product.Create(...)`, `Product.UpdateDetails(...)`, `ProductOptionGroup.AddOption(...)`, and `Product.CalculateFinalPrice(...)`, which enforce invariants at the boundary.
- **Common mistake it avoids**: A 900-line `ProductService` full of `if/else` checks mutating public setters and duplicating pricing formulas across endpoints.

---

## 3. Value Objects (`Money` & `Slug`) vs. Primitive Obsession

- **What problem it solves**: Passing raw `decimal amount, string currency` or unvalidated `string slug` around an application invites subtle bugs—mixed-case currency codes (`"usd"` vs `"USD"`), unrounded 4-decimal numbers, negative base prices, or spaces inside URL slugs.
- **How I implemented it here**:
  - [`Money.cs`](../backend/src/ProductCatalog.Domain/ValueObjects/Money.cs) inherits [`ValueObject.cs`](../backend/src/ProductCatalog.Domain/Common/ValueObject.cs), validates a 3-letter ASCII ISO 4217 currency code, normalizes it to uppercase, rounds to 2 decimals with `MidpointRounding.AwayFromZero`, and provides `Money.NonNegative(...)`.
  - [`Slug.cs`](../backend/src/ProductCatalog.Domain/ValueObjects/Slug.cs) uses compile-time `[GeneratedRegex]` methods to normalize titles and names into lowercase, hyphenated URL slugs under 200 characters.
- **Common mistake it avoids**: Repeating `currency.Trim().ToUpperInvariant()` and `Math.Round(..., 2)` in five different handlers and still missing one.

---

## 4. CQRS & Source-Generated Mediator (`Mediator.SourceGenerator`)

- **What problem it solves**: Traditional multi-method service interfaces (`IProductService` with 12 methods) accumulate dependencies that only one or two methods actually need. Meanwhile, reflection-based mediator libraries add startup assembly-scanning overhead.
- **How I implemented it here**:
  - Every operation in `ProductCatalog.Application/Features/` is an isolated `ICommand` or `IQuery` with its own single-purpose handler and `AbstractValidator<T>`.
  - I chose `Mediator.SourceGenerator` (`3.0.2`, MIT open-source) registered in [`Program.cs`](../backend/src/ProductCatalog.Api/Program.cs#L17-L26), returning `ValueTask<T>` with zero runtime reflection scanning.
  - Cross-cutting [`LoggingBehavior`](../backend/src/ProductCatalog.Application/Common/Behaviors/LoggingBehavior.cs) and [`ValidationBehavior`](../backend/src/ProductCatalog.Application/Common/Behaviors/ValidationBehavior.cs) wrap every request cleanly before the handler executes.
- **Common mistake it avoids**: Bloated constructor injection in controllers and duplicated validation/timing boilerplate inside every handler.

---

## 5. Repository & Unit of Work with EF Core

- **What problem it solves**: One of the most common .NET debates is *"Isn't `DbContext` already a Repository and Unit of Work?"* Yes—inside `Infrastructure`. The reason to keep thin interfaces (`ICategoryRepository`, `IProductRepository`, `IUnitOfWork`) in `ProductCatalog.Domain/Interfaces/` is to keep `ProductCatalog.Application` independent of EF Core and to give each query a clear domain name (`GetByIdWithOptionsAsync`, `GetDescendantCategoryIdsAsync`).
- **How I implemented it here**: Repositories expose explicit, domain-meaningful async methods returning materialized entities or tuples—never `IQueryable<T>`. Commands call `IUnitOfWork.SaveChangesAsync` once after all domain mutations succeed.
- **Common mistake it avoids**: Returning `IQueryable<T>` from generic repositories, which leaks EF Core tracking, `.Include(...)` syntax, and deferred-execution surprises straight into handlers.

---

## 6. EF Core & SQL Server Craftsmanship

### Time-Ordered `Guid.CreateVersion7()` Keys
- **Problem**: Random `Guid.NewGuid()` (`UUID v4`) primary keys scatter inserts across SQL Server's clustered index B-tree, causing page splits and index fragmentation.
- **Implementation**: [`BaseEntity.cs`](../backend/src/ProductCatalog.Domain/Common/BaseEntity.cs#L5) initializes `Id = Guid.CreateVersion7()`, and EF Core configurations set `.ValueGeneratedNever()`. You get monotonically increasing index locality *and* client-generated IDs before `SaveChangesAsync`.
- **Anti-pattern avoided**: Relying on `NEWID()` or waiting on database `IDENTITY` round-trips before wiring child foreign keys.

### `DeleteBehavior.Restrict` Across All Foreign Keys
- **Problem**: SQL Server rejects multiple `ON DELETE CASCADE` paths that converge on the same table (and cascade deletes clash with soft-delete architectures).
- **Implementation**: Every relationship in `Configurations/*.cs` uses `.OnDelete(DeleteBehavior.Restrict)`. Soft deletion cascades explicitly in domain methods (`Product.MarkAsRemoved()` -> `ProductOptionGroup.MarkAsRemoved()` -> `ProductOption.MarkAsRemoved()`).
- **Anti-pattern avoided**: Hitting SQL Server error `1785` (*"Introducing FOREIGN KEY constraint... may cause cycles or multiple cascade paths"*).

### Global Soft-Delete Filters + Filtered Unique Indexes
- **Problem**: If `Slug` has a plain `UNIQUE` index and you soft-delete `"Laptops"`, creating a new `"Laptops"` category later fails with a SQL unique constraint violation even though the deleted row is hidden.
- **Implementation**: [`ProductCatalogDbContext.cs`](../backend/src/ProductCatalog.Infrastructure/Persistence/ProductCatalogDbContext.cs#L23-L26) applies `HasQueryFilter(e => !e.IsRemoved)` globally, while [`CategoryConfiguration.cs`](../backend/src/ProductCatalog.Infrastructure/Persistence/Configurations/CategoryConfiguration.cs#L26-L28) and [`ProductConfiguration.cs`](../backend/src/ProductCatalog.Infrastructure/Persistence/Configurations/ProductConfiguration.cs#L26-L28) add `.HasFilter("[IsRemoved] = 0")` to the unique `Slug` index.
- **Anti-pattern avoided**: Remembering to write `.Where(x => !x.IsRemoved)` on every single LINQ query—or permanently blocking deleted product names.

### `AuditableEntityInterceptor`
- **Problem**: Manually assigning `CreatedAtUtc` and `UpdatedAtUtc` in every command handler is tedious and easy to forget on a status-toggle endpoint.
- **Implementation**: [`AuditableEntityInterceptor.cs`](../backend/src/ProductCatalog.Infrastructure/Persistence/Interceptors/AuditableEntityInterceptor.cs) hooks into `SavingChanges` / `SavingChangesAsync`, stamping UTC timestamps on `Added` and `Modified` `BaseEntity` entries and locking `CreatedAtUtc` against accidental overwrites.
- **Anti-pattern avoided**: Stale `UpdatedAtUtc` columns on partial updates.

### `AsNoTracking()` + `AsSplitQuery()`
- **Problem**: Joining `Products` -> `ProductOptionGroups` -> `ProductOptions` in a single `LEFT JOIN` query produces a Cartesian product (row multiplication) that inflates network payloads, while change-tracking read-only queries wastes memory.
- **Implementation**: [`ProductRepository.cs`](../backend/src/ProductCatalog.Infrastructure/Persistence/Repositories/ProductRepository.cs) uses `.AsNoTracking().AsSplitQuery()` on catalog reads and only opts into `asTracking: true` on write paths like `UpdateProductCommandHandler` and `DeleteProductCommandHandler`.
- **Anti-pattern avoided**: Slow single-query joins on multi-collection `Include` graphs.

### Safe Nested Collection Reconciliation on `PUT`
- **Problem**: When editing a product with option groups and options, deleting all child rows and re-inserting them destroys existing option `Id`s (breaking bookmarks, cart references, and audit history).
- **Implementation**: [`UpdateProductCommandHandler.cs`](../backend/src/ProductCatalog.Application/Features/Products/Commands/UpdateProduct/UpdateProductCommandHandler.cs#L66-L168) diffs incoming `Id`s against tracked children: missing IDs are soft-deleted, matching IDs are updated in place, and null/empty IDs are added as new entities.
- **Anti-pattern avoided**: Destructive "delete-all and recreate" collection updates.

---

## 7. Modeling Hierarchical Categories in SQL

- **What problem it solves**: Unlimited-depth category trees need fast tree rendering, ancestor breadcrumbs, descendant product filtering, and cycle prevention without brittle vendor-specific SQL triggers or 20 sequential database round-trips.
- **How I implemented it here**:
  - `Category` uses the **Adjacency List** pattern (`ParentCategoryId` nullable self-referencing FK).
  - [`CategoryRepository.GetDescendantCategoryIdsAsync`](../backend/src/ProductCatalog.Infrastructure/Persistence/Repositories/CategoryRepository.cs#L68-L104) selects only `(Id, ParentCategoryId)` pairs in a single lightweight query and runs a breadth-first search (`Queue<Guid>`) in memory—used both for inclusive category filtering (`GetProductsQueryHandler`) and cycle detection (`UpdateCategoryCommandHandler`).
  - [`GetCategoryTreeQueryHandler`](../backend/src/ProductCatalog.Application/Features/Categories/Queries/GetCategoryTree/GetCategoryTreeQueryHandler.cs) builds the full nested tree and rolls up `TotalProductCount` in $O(N)$ using a `Dictionary`.
- **Common mistake it avoids**: Recursive `await` queries inside a `foreach` loop (classic N+1 query explosion).

---

## 8. Thin Controllers & RFC 7807 `ProblemDetails`

- **What problem it solves**: Wrapping every controller action in `try/catch` blocks bloats endpoints and leads to inconsistent error JSON (`{ error: "..." }` in one endpoint, `{ message: "..." }` in another).
- **How I implemented it here**: [`CategoriesController.cs`](../backend/src/ProductCatalog.Api/Controllers/CategoriesController.cs) and [`ProductsController.cs`](../backend/src/ProductCatalog.Api/Controllers/ProductsController.cs) contain zero `try/catch` blocks. Every exception flows to [`GlobalExceptionHandler.cs`](../backend/src/ProductCatalog.Api/Middleware/GlobalExceptionHandler.cs), which returns standard RFC 7807 `ProblemDetails` or `ValidationProblemDetails` responses with exact status codes (`400`, `404`, `409`, `500`).
- **Common mistake it avoids**: Catching `Exception` in controllers and accidentally returning `200 OK` or leaking stack traces in production.

---

## 9. Frontend Craftsmanship with Nuxt, Vue, TypeScript & Nuxt UI

- **Instant Local Preview + Backend Source of Truth**: [`utils/pricing.ts`](../frontend/app/utils/pricing.ts) runs `calculateLocalPrice(...)` synchronously when a customer clicks an option so the UI reacts immediately, while [`ProductPriceCalculator.vue`](../frontend/app/components/catalog/ProductPriceCalculator.vue) debounces (`180 ms`) a call to `POST /api/v1/products/{id}/calculate-price`. That gives zero-latency UX while keeping the domain model authoritative for validation and rounding.
- **Strict Types & Composable Boundaries**: All API shapes live in [`types/catalog.ts`](../frontend/app/types/catalog.ts), error parsing lives in [`useApi.ts`](../frontend/app/composables/useApi.ts), and API calls live in [`useProducts.ts`](../frontend/app/composables/useProducts.ts) and [`useCategories.ts`](../frontend/app/composables/useCategories.ts). Vue pages and components never hardcode URLs or raw `fetch` error handling.

---

## 10. Hands-On Recipe: How to Add a New Feature to This Codebase

Want to practice extending this project—for example, adding an optional `Sku` property to `Product`? Follow this exact 6-step path from the inside out:

1. **Domain (`ProductCatalog.Domain`)**:
   Add the property (`public string? Sku { get; private set; }`), validate/normalize it inside `Product.Create(...)` and `Product.UpdateDetails(...)` in [`Product.cs`](../backend/src/ProductCatalog.Domain/Entities/Product.cs), throwing `DomainValidationException` if invalid.
2. **Infrastructure & Migration (`ProductCatalog.Infrastructure`)**:
   Configure column length/index in [`ProductConfiguration.cs`](../backend/src/ProductCatalog.Infrastructure/Persistence/Configurations/ProductConfiguration.cs), then generate and apply a migration with `dotnet ef migrations add AddProductSku ...` and `dotnet ef database update ...`.
3. **Application (`ProductCatalog.Application`)**:
   Add `Sku` to `CreateProductCommand`, `UpdateProductCommand`, their validators (`*CommandValidator.cs`), `ProductListItemResponse`, `ProductDetailResponse`, and [`ProductMappings.cs`](../backend/src/ProductCatalog.Application/Mappings/ProductMappings.cs).
4. **API (`ProductCatalog.Api`)**:
   Add `Sku` to `CreateProductRequest` and `UpdateProductRequest` in `Contracts/Products/` and forward it inside [`ProductsController.cs`](../backend/src/ProductCatalog.Api/Controllers/ProductsController.cs).
5. **Frontend (`frontend/app/`)**:
   Update `ProductListItemResponse`, `ProductDetailResponse`, and `ProductFormPayload` in [`types/catalog.ts`](../frontend/app/types/catalog.ts), then add the input field in [`ProductEditorForm.vue`](../frontend/app/components/admin/ProductEditorForm.vue) and display it in [`ProductCard.vue`](../frontend/app/components/catalog/ProductCard.vue) or [`pages/products/[id].vue`](../frontend/app/pages/products/[id].vue).
6. **Verify**:
   Run `dotnet build backend/ProductCatalog.sln` and `pnpm typecheck` in `frontend/` to confirm both sides compile cleanly.

---

## Further Reading

- [System Architecture & Repository Anatomy](./architecture.md)
- [Data Model & End-to-End Request Lifecycle](./data-workflow.md)
- [Getting Started](./getting-started.md)
