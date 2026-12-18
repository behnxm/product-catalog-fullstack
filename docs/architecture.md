# System Architecture & Repository Anatomy

This document walks through how I structured the Product Catalog application across the frontend, API, application, domain, and persistence layers. If you are exploring the repository for the first time, start here to understand where each responsibility lives and why the boundaries are drawn the way they are.

---

## 1. High-Level System Overview

The solution is split into two top-level applications under the repository root:

- **`frontend/`**: A Nuxt 4 (Vue 3 + TypeScript + Nuxt UI + Tailwind CSS v4) web application running on `http://localhost:3000`. It serves both the public storefront (`/`, `/products/[id]`) and the management console (`/admin/**`).
- **`backend/`**: An ASP.NET Core 11 Web API running on `http://localhost:5050` (and `https://localhost:7050` with the HTTPS launch profile) structured with Clean Architecture and backed by SQL Server.

```mermaid
flowchart LR
    Browser["Browser (Customer or Admin)"]
    Nuxt["Nuxt 4 Frontend<br/>Storefront & Admin UI<br/>(localhost:3000)"]
    Api["ProductCatalog.Api<br/>REST Controllers /api/v1<br/>& GlobalExceptionHandler<br/>(localhost:5050)"]
    App["ProductCatalog.Application<br/>Mediator Handlers, Validators<br/>& Pipeline Behaviors"]
    Domain["ProductCatalog.Domain<br/>Rich Entities, Value Objects<br/>& Repository Interfaces"]
    Infra["ProductCatalog.Infrastructure<br/>EF Core 11 DbContext,<br/>Repositories & Interceptors"]
    Sql["SQL Server 2022<br/>ProductCatalogDb<br/>(localhost:1433)"]

    Browser -->|"HTTP / Vue UI"| Nuxt
    Nuxt -->|"JSON over HTTP ($fetch)"| Api
    Api -->|"ISender.Send()"| App
    App -->|"Domain Rules & Interfaces"| Domain
    Infra -.->|"Implements Interfaces"| Domain
    App -->|"Invokes via DI"| Infra
    Infra -->|"T-SQL (EF Core)"| Sql
```

Notice that the browser never talks directly to the database, and the frontend only knows about JSON contracts exposed under `/api/v1`. Every business invariant—like ensuring a `SingleSelect` option group cannot have two selections or preventing circular category hierarchies—is enforced on the server inside the domain and application layers.

---

## 2. Backend Clean Architecture (The 4 Projects & The Dependency Rule)

The backend solution ([`backend/ProductCatalog.sln`](../backend/ProductCatalog.sln)) contains four projects inside `backend/src/`. The core rule governing all four projects is the **Dependency Rule**: source code dependencies only point inward toward the domain.

```mermaid
flowchart BT
    Api["ProductCatalog.Api<br/>(ASP.NET Core 11 Composition Root)"]
    Infra["ProductCatalog.Infrastructure<br/>(EF Core 11, SQL Server, Seeding)"]
    App["ProductCatalog.Application<br/>(CQRS, FluentValidation, Mappings)"]
    Domain["ProductCatalog.Domain<br/>(Zero External Dependencies)"]

    Api -->|"ProjectReference"| App
    Api -->|"ProjectReference"| Infra
    Infra -->|"ProjectReference"| App
    App -->|"ProjectReference"| Domain
```

### Layer Responsibilities & Boundaries

| Project | Target & Packages | What Belongs Here | What Is Strictly Forbidden |
| :--- | :--- | :--- | :--- |
| **`ProductCatalog.Domain`** | `net11.0`, **0 project references**, **0 NuGet packages** | Aggregate roots (`Product`), entities (`Category`, `ProductOptionGroup`, `ProductOption`), value objects (`Money`, `Slug`, `PriceCalculationResult`), enums, domain exceptions, repository & `IUnitOfWork` interfaces. | EF Core attributes/types, `DbContext`, ASP.NET Core HTTP types, `FluentValidation`, JSON serialization attributes, logging frameworks. |
| **`ProductCatalog.Application`** | `net11.0`, references `Domain`; packages: `FluentValidation` (`12.2.0`), `FluentValidation.DependencyInjectionExtensions` (`12.2.0`), `Mediator.Abstractions` (`3.0.2`), `Microsoft.Extensions.Logging.Abstractions` (`11.0.1`) | Commands, Queries, Handlers, `AbstractValidator<T>` classes, pipeline behaviors (`LoggingBehavior`, `ValidationBehavior`), response DTOs, static mapping extensions. | `DbContext` or SQL queries, `ControllerBase`, `HttpContext`, `IActionResult`, concrete repository implementations. |
| **`ProductCatalog.Infrastructure`** | `net11.0`, references `Application` (and transitively `Domain`); packages: `Microsoft.EntityFrameworkCore` (`11.0.1`), `Microsoft.EntityFrameworkCore.SqlServer` (`11.0.1`), `Microsoft.EntityFrameworkCore.Tools` (`11.0.1`) | `ProductCatalogDbContext`, `UnitOfWork`, `IEntityTypeConfiguration<T>` classes, `AuditableEntityInterceptor`, concrete repositories, EF Core migrations, `DatabaseSeeder`. | HTTP controllers, request DTOs, business pricing math (those stay in `Domain`). |
| **`ProductCatalog.Api`** | `net11.0`, references `Application` & `Infrastructure`; packages: `Mediator.SourceGenerator` (`3.0.2`), `Microsoft.AspNetCore.OpenApi` (`11.0.1`), `Microsoft.EntityFrameworkCore.Design` (`11.0.1`), `Scalar.AspNetCore` (`3.5.2`) | `Program.cs` composition root, REST controllers, HTTP request contracts, `GlobalExceptionHandler`, OpenAPI/Scalar setup, CORS, `/health` endpoint. | Direct `DbContext` queries inside controllers, business rules, or manual `try/catch` blocks around domain errors. |

### Why Dependency Arrows Point Inward

Keeping `ProductCatalog.Domain` completely free of NuGet packages means your business rules—how a `Money` value rounds, how a `Slug` normalizes, or how `Product.CalculateFinalPrice(...)` computes percentage and fixed adjustments—cannot silently become coupled to Entity Framework Core or ASP.NET Core. If you ever swap SQL Server for PostgreSQL or add a background worker alongside the Web API, `Domain` and `Application` do not need to change.

---

## 3. Complete Folder-by-Folder Anatomy

### `backend/src/ProductCatalog.Domain/`

| Folder | Key Files | Why It Exists |
| :--- | :--- | :--- |
| `Common/` | [`BaseEntity.cs`](../backend/src/ProductCatalog.Domain/Common/BaseEntity.cs), [`ValueObject.cs`](../backend/src/ProductCatalog.Domain/Common/ValueObject.cs) | `BaseEntity` provides shared identity (`Guid.CreateVersion7()`), soft-delete flag (`IsRemoved`), visibility flag (`IsActive`), and UTC audit timestamps. `ValueObject` provides structural equality semantics so value types compare by their components rather than object reference. |
| `Entities/` | [`Category.cs`](../backend/src/ProductCatalog.Domain/Entities/Category.cs), [`Product.cs`](../backend/src/ProductCatalog.Domain/Entities/Product.cs), [`ProductOptionGroup.cs`](../backend/src/ProductCatalog.Domain/Entities/ProductOptionGroup.cs), [`ProductOption.cs`](../backend/src/ProductCatalog.Domain/Entities/ProductOption.cs) | Encapsulates core state and invariants behind private/protected setters and factory/mutation methods. `Product` acts as the aggregate root for option groups and options. |
| `ValueObjects/` | [`Money.cs`](../backend/src/ProductCatalog.Domain/ValueObjects/Money.cs), [`Slug.cs`](../backend/src/ProductCatalog.Domain/ValueObjects/Slug.cs), [`PriceCalculationResult.cs`](../backend/src/ProductCatalog.Domain/ValueObjects/PriceCalculationResult.cs) | Replaces primitive `decimal`/`string` pairs with self-validating domain types (`Money` enforces 3-letter ISO currency codes and away-from-zero rounding; `Slug` generates clean lowercase hyphenated URL identifiers; `PriceCalculationResult` models itemized pricing output). |
| `Enums/` | [`OptionSelectionType.cs`](../backend/src/ProductCatalog.Domain/Enums/OptionSelectionType.cs), [`PriceAdjustmentType.cs`](../backend/src/ProductCatalog.Domain/Enums/PriceAdjustmentType.cs) | Defines whether an option group is `SingleSelect` or `MultiSelect`, and whether an option's delta is `FixedAmount` or `Percentage`. |
| `Exceptions/` | [`DomainException.cs`](../backend/src/ProductCatalog.Domain/Exceptions/DomainException.cs), [`DomainValidationException.cs`](../backend/src/ProductCatalog.Domain/Exceptions/DomainValidationException.cs), [`EntityNotFoundException.cs`](../backend/src/ProductCatalog.Domain/Exceptions/EntityNotFoundException.cs), [`ConflictException.cs`](../backend/src/ProductCatalog.Domain/Exceptions/ConflictException.cs) | Expresses business failures semantically inside `Domain` and `Application` without referencing HTTP status codes. `GlobalExceptionHandler` translates these into `400`, `404`, and `409` responses at the API edge. |
| `Interfaces/` | [`IRepository.cs`](../backend/src/ProductCatalog.Domain/Interfaces/IRepository.cs), [`ICategoryRepository.cs`](../backend/src/ProductCatalog.Domain/Interfaces/ICategoryRepository.cs), [`IProductRepository.cs`](../backend/src/ProductCatalog.Domain/Interfaces/IProductRepository.cs), [`IUnitOfWork.cs`](../backend/src/ProductCatalog.Domain/Interfaces/IUnitOfWork.cs) | Persistence abstractions owned by the domain and implemented in `Infrastructure`, keeping `Application` decoupled from EF Core. |

### `backend/src/ProductCatalog.Application/`

| Folder | Key Files | Why It Exists |
| :--- | :--- | :--- |
| `Common/Behaviors/` | [`LoggingBehavior.cs`](../backend/src/ProductCatalog.Application/Common/Behaviors/LoggingBehavior.cs), [`ValidationBehavior.cs`](../backend/src/ProductCatalog.Application/Common/Behaviors/ValidationBehavior.cs) | Cross-cutting Mediator pipeline behaviors that wrap every `ICommand` and `IQuery` with execution timing/warning logs (> 500 ms threshold) and automatic `FluentValidation` checks. |
| `Common/Models/` | [`PagedResult.cs`](../backend/src/ProductCatalog.Application/Common/Models/PagedResult.cs) | Generic pagination envelope (`Items`, `TotalCount`, `Page`, `PageSize`, `TotalPages`, `HasPreviousPage`, `HasNextPage`). |
| `Mappings/` | [`CategoryMappings.cs`](../backend/src/ProductCatalog.Application/Mappings/CategoryMappings.cs), [`ProductMappings.cs`](../backend/src/ProductCatalog.Application/Mappings/ProductMappings.cs) | Explicit, compile-time-checked static extension methods that convert domain entities and `PriceCalculationResult` into response DTOs without runtime reflection overhead. |
| `Features/Categories/` | `Commands/` (`CreateCategory`, `UpdateCategory`, `ToggleCategoryStatus`, `DeleteCategory`), `Queries/` (`GetCategoryTree`, `GetCategoriesFlat`, `GetCategoryById`), `Models/` (`CategoryResponse`, `CategoryTreeNodeResponse`, `CategoryBreadcrumbResponse`) | Vertical feature slices for category use cases. Each command/query folder groups the request record, its handler, and (where applicable) its validator together. |
| `Features/Products/` | `Commands/` (`CreateProduct`, `UpdateProduct`, `ToggleProductStatus`, `DeleteProduct`, shared `ProductOptionGroupInputValidator`), `Queries/` (`GetProducts`, `GetProductById`, `CalculateProductPrice`), `Models/` (`ProductListItemResponse`, `ProductDetailResponse`, `ProductOptionGroupResponse`, `ProductOptionResponse`, `ProductOptionGroupInput`, `ProductOptionInput`, `CalculateProductPriceResponse`) | Vertical feature slices for product catalog browsing, admin management, and dynamic option pricing. |

### `backend/src/ProductCatalog.Infrastructure/`

| Folder | Key Files | Why It Exists |
| :--- | :--- | :--- |
| `Persistence/` | [`ProductCatalogDbContext.cs`](../backend/src/ProductCatalog.Infrastructure/Persistence/ProductCatalogDbContext.cs), [`UnitOfWork.cs`](../backend/src/ProductCatalog.Infrastructure/Persistence/UnitOfWork.cs) | Defines the EF Core `DbSet<T>` properties, applies entity configurations and global soft-delete filters, and coordinates `SaveChangesAsync` and explicit database transactions. |
| `Persistence/Interceptors/` | [`AuditableEntityInterceptor.cs`](../backend/src/ProductCatalog.Infrastructure/Persistence/Interceptors/AuditableEntityInterceptor.cs) | Automatically sets `CreatedAtUtc` and `UpdatedAtUtc` on `BaseEntity` instances during `SaveChanges` / `SaveChangesAsync`. |
| `Persistence/Configurations/` | [`CategoryConfiguration.cs`](../backend/src/ProductCatalog.Infrastructure/Persistence/Configurations/CategoryConfiguration.cs), [`ProductConfiguration.cs`](../backend/src/ProductCatalog.Infrastructure/Persistence/Configurations/ProductConfiguration.cs), [`ProductOptionGroupConfiguration.cs`](../backend/src/ProductCatalog.Infrastructure/Persistence/Configurations/ProductOptionGroupConfiguration.cs), [`ProductOptionConfiguration.cs`](../backend/src/ProductCatalog.Infrastructure/Persistence/Configurations/ProductOptionConfiguration.cs) | Fluent `IEntityTypeConfiguration<T>` mappings keeping database schema rules (table names, column lengths, decimal precision, complex types, filtered unique indexes, `DeleteBehavior.Restrict`) out of domain entities. |
| `Persistence/Repositories/` | [`Repository.cs`](../backend/src/ProductCatalog.Infrastructure/Persistence/Repositories/Repository.cs), [`CategoryRepository.cs`](../backend/src/ProductCatalog.Infrastructure/Persistence/Repositories/CategoryRepository.cs), [`ProductRepository.cs`](../backend/src/ProductCatalog.Infrastructure/Persistence/Repositories/ProductRepository.cs) | Concrete EF Core implementations of the domain repository contracts, encapsulating split queries, filtering, sorting, pagination, and in-memory hierarchy lookups. |
| `Persistence/Migrations/` | [`20261217170554_InitialCreate.cs`](../backend/src/ProductCatalog.Infrastructure/Persistence/Migrations/20261217170554_InitialCreate.cs), [`ProductCatalogDbContextModelSnapshot.cs`](../backend/src/ProductCatalog.Infrastructure/Persistence/Migrations/ProductCatalogDbContextModelSnapshot.cs) | Versioned EF Core schema migrations for SQL Server. |
| `Persistence/Seeding/` | [`DatabaseSeeder.cs`](../backend/src/ProductCatalog.Infrastructure/Persistence/Seeding/DatabaseSeeder.cs) | Idempotently populates an empty database in Development with a 3-level category tree (11 categories) and 8 configurable products with realistic option groups. |

### `backend/src/ProductCatalog.Api/`

| Folder | Key Files | Why It Exists |
| :--- | :--- | :--- |
| `Controllers/` | [`CategoriesController.cs`](../backend/src/ProductCatalog.Api/Controllers/CategoriesController.cs), [`ProductsController.cs`](../backend/src/ProductCatalog.Api/Controllers/ProductsController.cs) | Thin HTTP endpoints under `api/v1/categories` and `api/v1/products` that translate HTTP inputs into Mediator commands/queries and return typed `ActionResult` responses. |
| `Contracts/` | `Categories/` (`CreateCategoryRequest`, `UpdateCategoryRequest`, `ToggleStatusRequest`), `Products/` (`CreateProductRequest`, `UpdateProductRequest`, `CalculateProductPriceRequest`) | Dedicated HTTP request payload records decoupled from Application commands/queries. |
| `Middleware/` | [`GlobalExceptionHandler.cs`](../backend/src/ProductCatalog.Api/Middleware/GlobalExceptionHandler.cs) | Implements `IExceptionHandler` to map validation, not-found, conflict, and unhandled exceptions into standardized RFC 7807 `ProblemDetails` JSON responses. |
| `Properties/` | [`launchSettings.json`](../backend/src/ProductCatalog.Api/Properties/launchSettings.json) | Local development launch profiles (`http://localhost:5050` and `https://localhost:7050;http://localhost:5050`). |

### Why Separate API `Contracts`, Application `Commands`/`Responses`, and Domain Entities?

If you are coming from simpler CRUD apps, having `CreateCategoryRequest` in `Api`, `CreateCategoryCommand` in `Application`, `Category` in `Domain`, and `CategoryResponse` in `Application` might look repetitive at first. I kept them separate for three practical reasons:

1. **HTTP shape vs. Application intent**: Route parameters (like `Guid id` in `PUT /api/v1/products/{id}`) come from the URL, while the JSON body carries the fields (`UpdateProductRequest`). Combining them into `UpdateProductCommand(id, ...)` in the controller keeps the request body clean and prevents clients from spoofing mismatched IDs in the JSON payload.
2. **Never leaking Domain entities**: Returning a `Category` or `Product` directly from a controller exposes internal backing fields, navigation cycles (`Category.ParentCategory` -> `SubCategories`), and domain mutation surface to JSON serializers. Returning explicit response DTOs (`CategoryResponse`, `ProductDetailResponse`) guarantees the API contract stays stable even when domain internals evolve.
3. **Clean versioning**: If `/api/v2/products` ever needs a different request payload shape, you can add a new contract without rewriting the underlying Application handler or Domain entity.

### `frontend/app/`

| Folder | Key Files | Why It Exists |
| :--- | :--- | :--- |
| `types/` | [`catalog.ts`](../frontend/app/types/catalog.ts) | Strict TypeScript interfaces and union types mirroring the backend API contracts (`ProductDetailResponse`, `CategoryTreeNodeResponse`, `CalculateProductPriceResponse`, `ApiProblemDetails`, etc.). |
| `utils/` | [`pricing.ts`](../frontend/app/utils/pricing.ts), [`formatters.ts`](../frontend/app/utils/formatters.ts) | Pure helper functions with zero Nuxt/API side effects: client-side instant option pricing (`calculateLocalPrice`, `computeEditorPriceRange`) and `Intl` currency/date formatting. |
| `composables/` | [`useApi.ts`](../frontend/app/composables/useApi.ts), [`useCategories.ts`](../frontend/app/composables/useCategories.ts), [`useProducts.ts`](../frontend/app/composables/useProducts.ts) | Centralized `$fetch` wrapper with `ProblemDetails` error extraction (`extractApiError`) and typed API client functions plus `flattenCategoryTree`. |
| `layouts/` | [`default.vue`](../frontend/app/layouts/default.vue), [`admin.vue`](../frontend/app/layouts/admin.vue) | Separates the public storefront shell (top sticky header + footer) from the admin console shell (responsive sidebar navigation + section header). |
| `components/catalog/` | [`CategoryTreeSidebar.vue`](../frontend/app/components/catalog/CategoryTreeSidebar.vue), [`CategoryTreeNode.vue`](../frontend/app/components/catalog/CategoryTreeNode.vue), [`ProductCard.vue`](../frontend/app/components/catalog/ProductCard.vue), [`ProductPriceCalculator.vue`](../frontend/app/components/catalog/ProductPriceCalculator.vue) | Storefront UI building blocks: recursive expandable category tree, product summary cards, and the interactive option configurator with live price breakdown. |
| `components/admin/` | [`CategoryAdminTreeItem.vue`](../frontend/app/components/admin/CategoryAdminTreeItem.vue), [`CategoryFormModal.vue`](../frontend/app/components/admin/CategoryFormModal.vue), [`ProductEditorForm.vue`](../frontend/app/components/admin/ProductEditorForm.vue) | Admin UI components: recursive category tree rows with inline actions, Zod-validated category modal, and the full product + option-group builder with presets and live min/max preview. |
| `pages/` | [`index.vue`](../frontend/app/pages/index.vue), [`products/[id].vue`](../frontend/app/pages/products/[id].vue), [`admin/index.vue`](../frontend/app/pages/admin/index.vue), [`admin/categories/index.vue`](../frontend/app/pages/admin/categories/index.vue), [`admin/products/index.vue`](../frontend/app/pages/admin/products/index.vue), [`admin/products/create.vue`](../frontend/app/pages/admin/products/create.vue), [`admin/products/[id]/edit.vue`](../frontend/app/pages/admin/products/[id]/edit.vue) | File-based Nuxt routes tying layouts, composables, and components together via `useAsyncData`. |

---

## 4. Core Architectural Patterns Used

### CQRS (Command Query Responsibility Segregation)

Inside `ProductCatalog.Application/Features/`, every use case is explicitly modeled as either:
- An **`ICommand<TResponse>` / `ICommand`** that mutates state (e.g., `CreateProductCommand`, `DeleteCategoryCommand`, `ToggleProductStatusCommand`), or
- An **`IQuery<TResponse>`** that reads or computes state without database writes (e.g., `GetCategoryTreeQuery`, `GetProductsQuery`, `CalculateProductPriceQuery`).

Separating reads from writes keeps handlers small, focused, and easy to reason about—for example, read queries use `.AsNoTracking()` while write commands like `UpdateProductCommandHandler` load tracked entities.

### Mediator (`Mediator.SourceGenerator`) & Pipeline Behaviors

Rather than injecting multiple application services into controllers, both controllers inject a single `ISender` from `Mediator`.

In [`Program.cs`](../backend/src/ProductCatalog.Api/Program.cs), `AddMediator(...)` registers two pipeline behaviors that execute around every dispatched command and query:

1. **`LoggingBehavior<TMessage, TResponse>`**: Records a high-resolution timestamp via `Stopwatch.GetTimestamp()`, logs normal completion at `Information`, emits a `Warning` if execution exceeds `500 ms`, and logs failures before rethrowing.
2. **`ValidationBehavior<TMessage, TResponse>`**: Resolves all `IValidator<TMessage>` instances registered in DI (via `AddValidatorsFromAssembly` in [`Application/DependencyInjection.cs`](../backend/src/ProductCatalog.Application/DependencyInjection.cs)), runs them in parallel with `Task.WhenAll`, and throws `FluentValidation.ValidationException` if any failures occur—stopping invalid requests before the handler ever touches the database.

> **Why is `Mediator.SourceGenerator` referenced in `ProductCatalog.Api` while `Mediator.Abstractions` lives in `ProductCatalog.Application`?**
> `Mediator.Abstractions` gives `Application` the `ICommand`, `IQuery`, `ICommandHandler`, `IQueryHandler`, `IPipelineBehavior`, and `ISender` contracts without pulling source-generation tooling into inner layers. `Mediator.SourceGenerator` runs at compile time in the composition root (`ProductCatalog.Api`), scanning `typeof(ProductCatalog.Application.DependencyInjection).Assembly` and generating a zero-reflection, strongly typed dispatch table into `AddMediator(...)`.

### Repository & Unit of Work

`ProductCatalog.Domain/Interfaces/` defines `IRepository<T>`, `ICategoryRepository`, `IProductRepository`, and `IUnitOfWork`. `ProductCatalog.Infrastructure` implements them against `ProductCatalogDbContext`. Handlers call repository methods for domain-oriented queries (such as `GetByIdWithOptionsAsync` or `GetDescendantCategoryIdsAsync`) and call `IUnitOfWork.SaveChangesAsync` once at the end of a command so all changes commit atomically.

### Rich Domain Model & Value Objects

Entities are not passive property bags:
- **`Product`** owns `_optionGroups` as a private list exposed only as `IReadOnlyCollection<ProductOptionGroup>`. You mutate options through `AddOptionGroup(...)`, `RemoveOptionGroup(...)`, and `ProductOptionGroup` methods (`Update`, `AddOption`, `UpdateOption`, `RemoveOption`), and you price configurations via `CalculateFinalPrice(...)`, `GetDefaultOptionIds()`, and `GetPriceRange()`.
- **`Money`** validates 3-letter ISO 4217 currency codes, rounds amounts to 2 decimal places (`MidpointRounding.AwayFromZero`), and prevents negative base prices via `Money.NonNegative(...)`.
- **`Slug`** uses compiled `[GeneratedRegex]` helpers to produce clean lowercase, hyphen-separated slugs capped at 200 characters.
- **`BaseEntity`** enforces consistent identity (`Guid.CreateVersion7()`), soft-deletion (`MarkAsRemoved()`), active flags, and UTC timestamps.

### Cross-Cutting Concerns

- **Automatic Audit Timestamps**: [`AuditableEntityInterceptor`](../backend/src/ProductCatalog.Infrastructure/Persistence/Interceptors/AuditableEntityInterceptor.cs) intercepts `SaveChanges` / `SaveChangesAsync` and stamps `CreatedAtUtc` / `UpdatedAtUtc` automatically on `Added` and `Modified` `BaseEntity` entries, while marking `CreatedAtUtc` as unmodified on updates.
- **Global Soft-Delete Query Filters**: [`ProductCatalogDbContext.OnModelCreating`](../backend/src/ProductCatalog.Infrastructure/Persistence/ProductCatalogDbContext.cs#L17-L27) applies `.HasQueryFilter(e => !e.IsRemoved)` to `Category`, `Product`, `ProductOptionGroup`, and `ProductOption`, so soft-deleted rows are excluded from normal queries automatically.
- **Centralized RFC 7807 `ProblemDetails`**: [`GlobalExceptionHandler`](../backend/src/ProductCatalog.Api/Middleware/GlobalExceptionHandler.cs) converts `FluentValidation.ValidationException` (`400`), `DomainValidationException` (`400`), `EntityNotFoundException` (`404`), `ConflictException` (`409`), `BadHttpRequestException` (`400`), and unexpected exceptions (`500`) into standard `ProblemDetails` / `ValidationProblemDetails` JSON responses.

### Frontend Architecture

- **Layout Split**: [`layouts/default.vue`](../frontend/app/layouts/default.vue) provides the customer-facing header and footer, while [`layouts/admin.vue`](../frontend/app/layouts/admin.vue) provides the responsive admin sidebar and section header activated via `definePageMeta({ layout: 'admin' })`.
- **Centralized `$fetch` Wrapper**: [`useApi.ts`](../frontend/app/composables/useApi.ts) reads `runtimeConfig.public.apiBase` (defaulting to `http://localhost:5050/api/v1`) and normalizes RFC 7807 error payloads via `extractApiError`.
- **Domain Composables**: [`useProducts.ts`](../frontend/app/composables/useProducts.ts) and [`useCategories.ts`](../frontend/app/composables/useCategories.ts) encapsulate every endpoint call and tree-flattening helper so `.vue` pages and components stay declarative.
- **Pure Pricing Utility**: [`utils/pricing.ts`](../frontend/app/utils/pricing.ts) mirrors the domain's fixed and percentage math for zero-latency UI updates while [`ProductPriceCalculator.vue`](../frontend/app/components/catalog/ProductPriceCalculator.vue) verifies every selection change against `POST /api/v1/products/{id}/calculate-price`.

---

## Further Reading

- Next: [Data Model & End-to-End Request Lifecycle](./data-workflow.md) for the database ER diagram, sequence diagrams, and full API reference.
- Also see: [Getting Started](./getting-started.md) and [Engineering Guide](./engineering-guide.md).
