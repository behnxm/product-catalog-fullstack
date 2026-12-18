# Data Model & End-to-End Request Lifecycle

This document covers two things: how the catalog data is structured in SQL Server, and what happens step by step—from the first click in the browser to the final database query and response—across every major workflow in the application.

---

## 1. Database Schema & Entity-Relationship Diagram

The database (`ProductCatalogDb`) consists of four tables configured via EF Core fluent configurations in `ProductCatalog.Infrastructure/Persistence/Configurations/` and created by [`20261217170554_InitialCreate.cs`](../backend/src/ProductCatalog.Infrastructure/Persistence/Migrations/20261217170554_InitialCreate.cs).

```mermaid
erDiagram
    Categories ||--o{ Categories : "ParentCategoryId (self-ref)"
    Categories ||--o{ Products : "CategoryId"
    Products ||--o{ ProductOptionGroups : "ProductId"
    ProductOptionGroups ||--o{ ProductOptions : "ProductOptionGroupId"

    Categories {
        uniqueidentifier Id PK "Guid v7"
        nvarchar(150) Name
        nvarchar(200) Slug "Filtered Unique [IsRemoved]=0"
        nvarchar(500) Description "Nullable"
        int DisplayOrder
        uniqueidentifier ParentCategoryId FK "Nullable"
        bit IsActive
        bit IsRemoved
        datetime2 CreatedAtUtc
        datetime2 UpdatedAtUtc
    }

    Products {
        uniqueidentifier Id PK "Guid v7"
        nvarchar(200) Title
        nvarchar(200) Slug "Filtered Unique [IsRemoved]=0"
        nvarchar(4000) Description
        decimal(18_2) BasePrice "Money.Amount"
        nvarchar(3) Currency "Money.Currency"
        uniqueidentifier CategoryId FK
        bit IsActive
        bit IsRemoved
        datetime2 CreatedAtUtc
        datetime2 UpdatedAtUtc
    }

    ProductOptionGroups {
        uniqueidentifier Id PK "Guid v7"
        uniqueidentifier ProductId FK
        nvarchar(150) Name
        nvarchar(30) SelectionType "SingleSelect | MultiSelect"
        bit IsRequired
        int DisplayOrder
        bit IsActive
        bit IsRemoved
        datetime2 CreatedAtUtc
        datetime2 UpdatedAtUtc
    }

    ProductOptions {
        uniqueidentifier Id PK "Guid v7"
        uniqueidentifier ProductOptionGroupId FK
        nvarchar(150) Name
        nvarchar(30) PriceAdjustmentType "FixedAmount | Percentage"
        decimal(18_2) PriceAdjustmentAmount
        bit IsDefault
        int DisplayOrder
        bit IsActive
        bit IsRemoved
        datetime2 CreatedAtUtc
        datetime2 UpdatedAtUtc
    }
```

### Key Database-Level Rules

1. **Client-Side UUID v7 Keys (`ValueGeneratedNever`)**:
   Every entity inherits `Id = Guid.CreateVersion7()` in [`BaseEntity.cs`](../backend/src/ProductCatalog.Domain/Common/BaseEntity.cs), and all four `IEntityTypeConfiguration<T>` classes mark `.Property(x => x.Id).ValueGeneratedNever()`. Because keys are generated in .NET before `SaveChangesAsync`, parent-child foreign keys (`Product.Id` -> `ProductOptionGroup.ProductId` -> `ProductOption.ProductOptionGroupId`) are known immediately in memory, and time-ordered v7 GUIDs avoid random page splits in SQL Server clustered indexes.
2. **Filtered Unique Indexes on `Slug` (`[IsRemoved] = 0`)**:
   Both [`CategoryConfiguration.cs`](../backend/src/ProductCatalog.Infrastructure/Persistence/Configurations/CategoryConfiguration.cs) and [`ProductConfiguration.cs`](../backend/src/ProductCatalog.Infrastructure/Persistence/Configurations/ProductConfiguration.cs) define a unique index on `Slug` with `.HasFilter("[IsRemoved] = 0")`. This enforces uniqueness among live records while letting you soft-delete a category or product and reuse its name/slug later without database constraint collisions.
3. **`DeleteBehavior.Restrict` & Domain Soft-Delete Cascading**:
   All four foreign keys use `DeleteBehavior.Restrict` so SQL Server never fails with multiple cascade path errors and physical `DELETE` statements cannot accidentally wipe related records. Instead, soft deletion is explicit in domain code: calling [`Product.MarkAsRemoved()`](../backend/src/ProductCatalog.Domain/Entities/Product.cs#L107-L114) marks the `Product`, every non-removed `ProductOptionGroup`, and (via [`ProductOptionGroup.MarkAsRemoved()`](../backend/src/ProductCatalog.Domain/Entities/ProductOptionGroup.cs#L144-L151)) every non-removed `ProductOption` as `IsRemoved = true` and `IsActive = false`.
4. **`ComplexProperty` Mapping for `Money`**:
   [`ProductConfiguration.cs`](../backend/src/ProductCatalog.Infrastructure/Persistence/Configurations/ProductConfiguration.cs#L34-L45) maps `Product.BasePrice` as an EF Core `ComplexProperty` into two columns on `Products`: `BasePrice` (`decimal(18,2)`) and `Currency` (`nvarchar(3)`). There is no separate table or nullable owned-entity join.
5. **Human-Readable String Enum Storage**:
   `OptionSelectionType` (`SingleSelect`, `MultiSelect`) and `PriceAdjustmentType` (`FixedAmount`, `Percentage`) are stored as `nvarchar(30)` strings via `.HasConversion<string>()` in [`ProductOptionGroupConfiguration.cs`](../backend/src/ProductCatalog.Infrastructure/Persistence/Configurations/ProductOptionGroupConfiguration.cs) and [`ProductOptionConfiguration.cs`](../backend/src/ProductCatalog.Infrastructure/Persistence/Configurations/ProductOptionConfiguration.cs), and serialized as strings over HTTP via `JsonStringEnumConverter` in [`Program.cs`](../backend/src/ProductCatalog.Api/Program.cs#L33).

---

## 2. End-to-End Execution Lifecycle Traces

### Flow A — Write Path: Creating or Updating a Product with Nested Option Groups & Options

```mermaid
sequenceDiagram
    actor Admin
    participant Form as ProductEditorForm.vue
    participant Composable as useProducts.ts
    participant Ctrl as ProductsController
    participant Pipe as Mediator Pipeline<br/>(Logging + Validation)
    participant Handler as Create/UpdateProductCommandHandler
    participant Domain as Product Aggregate<br/>(Product / Group / Option)
    participant Repo as Repositories & UnitOfWork
    participant Interceptor as AuditableEntityInterceptor
    participant Db as SQL Server

    Admin->>Form: Edit product & option groups, click Save
    Form->>Form: validateForm() + build ProductFormPayload
    Form->>Composable: createProduct(payload) / updateProduct(id, payload)
    Composable->>Ctrl: POST /api/v1/products or PUT /api/v1/products/{id}
    Ctrl->>Pipe: sender.Send(CreateProductCommand / UpdateProductCommand)
    Pipe->>Pipe: LoggingBehavior starts Stopwatch
    Pipe->>Pipe: ValidationBehavior runs FluentValidation rules
    Pipe->>Handler: Handle(command, ct)
    Handler->>Repo: Verify Category exists & Slug is unique
    alt Create
        Handler->>Domain: Product.Create(...) + AddOptionGroup(...) + AddOption(...)
        Handler->>Repo: productRepository.AddAsync(product)
    else Update
        Handler->>Repo: GetByIdWithOptionsAsync(id, asTracking: true)
        Handler->>Domain: product.UpdateDetails(...)
        Handler->>Handler: ReconcileOptionGroups() & ReconcileOptions()<br/>(remove missing, update existing, add new)
    end
    Handler->>Repo: unitOfWork.SaveChangesAsync(ct)
    Repo->>Interceptor: SavingChangesAsync triggers ApplyAuditTimestamps()
    Interceptor->>Db: INSERT / UPDATE in SQL Server transaction
    Db-->>Repo: Committed
    Handler->>Repo: Re-fetch GetByIdWithOptionsAsync(asTracking: false)<br/>+ GetAncestorChainAsync()
    Handler-->>Ctrl: ProductDetailResponse (via ToDetailResponse)
    Ctrl-->>Composable: 201 Created / 200 OK JSON
    Composable-->>Form: Resolve promise
    Form-->>Admin: Show success toast & redirect to /admin/products
```

#### Step-by-Step Walkthrough

1. **Admin UI Submission ([`ProductEditorForm.vue`](../frontend/app/components/admin/ProductEditorForm.vue))**: When the admin clicks **Create Product** or **Save Product Changes**, `handleSubmit()` runs client-side `validateForm()`, normalizes strings/numbers into a `ProductFormPayload`, and emits `submit` to [`pages/admin/products/create.vue`](../frontend/app/pages/admin/products/create.vue) or [`pages/admin/products/[id]/edit.vue`](../frontend/app/pages/admin/products/[id]/edit.vue).
2. **Typed API Call ([`useProducts.ts`](../frontend/app/composables/useProducts.ts))**: `createProduct(payload)` sends `POST /api/v1/products` or `updateProduct(id, payload)` sends `PUT /api/v1/products/{id}` using [`useApi.ts`](../frontend/app/composables/useApi.ts).
3. **JSON Binding & Controller Mapping ([`ProductsController.cs`](../backend/src/ProductCatalog.Api/Controllers/ProductsController.cs))**: ASP.NET Core deserializes `CreateProductRequest` or `UpdateProductRequest` using camelCase naming and `JsonStringEnumConverter` (configured in [`Program.cs`](../backend/src/ProductCatalog.Api/Program.cs#L28-L34)). `ProductsController.Create` / `Update` wraps the payload into `CreateProductCommand` or `UpdateProductCommand` and dispatches it via `sender.Send(...)`.
4. **Pipeline Behaviors**:
   - [`LoggingBehavior.cs`](../backend/src/ProductCatalog.Application/Common/Behaviors/LoggingBehavior.cs) captures a start timestamp and wraps the request.
   - [`ValidationBehavior.cs`](../backend/src/ProductCatalog.Application/Common/Behaviors/ValidationBehavior.cs) runs [`CreateProductCommandValidator`](../backend/src/ProductCatalog.Application/Features/Products/Commands/CreateProduct/CreateProductCommandValidator.cs) or [`UpdateProductCommandValidator`](../backend/src/ProductCatalog.Application/Features/Products/Commands/UpdateProduct/UpdateProductCommandValidator.cs), along with [`ProductOptionGroupInputValidator`](../backend/src/ProductCatalog.Application/Features/Products/Commands/ProductOptionGroupInputValidator.cs) for every nested group and option (checking required fields, unique group/option names, percentage >= -100%, and at most one active default on `SingleSelect` groups).
5. **Handler Execution & Nested Reconciliation**:
   - **Create ([`CreateProductCommandHandler.cs`](../backend/src/ProductCatalog.Application/Features/Products/Commands/CreateProduct/CreateProductCommandHandler.cs))**: Checks `categoryRepository.ExistsAsync`, constructs `Money.NonNegative(...)` and `Product.Create(...)`, verifies `productRepository.SlugExistsAsync`, adds each option group (`product.AddOptionGroup`) and option (`group.AddOption`), and queues the aggregate via `productRepository.AddAsync`.
   - **Update ([`UpdateProductCommandHandler.cs`](../backend/src/ProductCatalog.Application/Features/Products/Commands/UpdateProduct/UpdateProductCommandHandler.cs))**: Loads the full product graph with `asTracking: true`, validates category and slug uniqueness (excluding `command.Id`), calls `product.UpdateDetails(...)`, and runs `ReconcileOptionGroups` / `ReconcileOptions`:
     - Any existing group or option whose `Id` is absent from the incoming payload is soft-deleted (`product.RemoveOptionGroup` / `group.RemoveOption`).
     - Any item with a matching `Id` is updated in place (`existingGroup.Update(...)` / `group.UpdateOption(...)`).
     - Any item with `Id == null` or `Guid.Empty` is created as a new child entity (`product.AddOptionGroup(...)` / `group.AddOption(...)`).
6. **Persistence & Audit Stamping**: `unitOfWork.SaveChangesAsync` triggers [`AuditableEntityInterceptor`](../backend/src/ProductCatalog.Infrastructure/Persistence/Interceptors/AuditableEntityInterceptor.cs), which populates `CreatedAtUtc` and `UpdatedAtUtc` on `Added` entries and updates `UpdatedAtUtc` (while preserving `CreatedAtUtc`) on `Modified` entries before committing SQL Server changes.
7. **Response Mapping & UI Redirect**: The handler re-queries the saved product (`asTracking: false`) plus its category breadcrumb chain via `GetAncestorChainAsync`, maps to `ProductDetailResponse` using [`ProductMappings.ToDetailResponse`](../backend/src/ProductCatalog.Application/Mappings/ProductMappings.cs), returns `201 Created` (with `Location` header via `CreatedAtAction`) or `200 OK`, and the admin page shows a success toast and navigates back to `/admin/products`.

---

### Flow B — Dynamic Pricing Path: Selecting Options on Storefront to Final Price

```mermaid
sequenceDiagram
    actor Customer
    participant Calc as ProductPriceCalculator.vue
    participant Local as utils/pricing.ts
    participant Composable as useProducts.ts
    participant Ctrl as ProductsController
    participant Pipe as Mediator Pipeline<br/>(Logging + Validation)
    participant Handler as CalculateProductPriceQueryHandler
    participant Repo as ProductRepository
    participant Domain as Product.CalculateFinalPrice()

    Customer->>Calc: Click Quality Grade / Warranty / Add-on card
    Calc->>Calc: selectOption() updates selectedOptionIds
    Calc->>Local: calculateLocalPrice(...) [synchronous]
    Local-->>Calc: Instant UI breakdown & delta preview
    Calc->>Calc: Debounce 180 ms
    Calc->>Composable: calculatePrice(productId, selectedOptionIds)
    Composable->>Ctrl: POST /api/v1/products/{id}/calculate-price
    Ctrl->>Pipe: sender.Send(CalculateProductPriceQuery)
    Pipe->>Pipe: LoggingBehavior + CalculateProductPriceQueryValidator
    Pipe->>Handler: Handle(query, ct)
    Handler->>Repo: GetByIdWithOptionsAsync(id, asTracking: false)
    Repo-->>Handler: Product + OptionGroups + Options (AsSplitQuery)
    Handler->>Domain: product.CalculateFinalPrice(selectedOptionIds)
    Domain->>Domain: Validate active options, required groups,<br/>SingleSelect uniqueness, compute deltas & clamp >= 0
    Domain-->>Handler: PriceCalculationResult
    Handler-->>Ctrl: CalculateProductPriceResponse
    Ctrl-->>Composable: 200 OK JSON
    Composable-->>Calc: serverPricing updated ("Verified price")
    Calc-->>Customer: Displays verified Final Configured Price
```

#### Step-by-Step Walkthrough

1. **Initial Hydration ([`pages/products/[id].vue`](../frontend/app/pages/products/[id].vue))**: When the storefront product page loads, `GET /api/v1/products/{id}` returns `ProductDetailResponse`, which already includes `defaultOptionIds` and `defaultCalculatedPrice` computed by the backend so the initial render is immediately verified without a second round-trip.
2. **Instant Client-Side Feedback ([`ProductPriceCalculator.vue`](../frontend/app/components/catalog/ProductPriceCalculator.vue))**: When a customer clicks an option card, `selectOption(group, option)` updates `selectedOptionIds` (enforcing radio replacement for `SingleSelect` and toggling for `MultiSelect`). The `localPricing` computed property synchronously calls `calculateLocalPrice(...)` in [`utils/pricing.ts`](../frontend/app/utils/pricing.ts) so the itemized list updates with zero perceived lag.
3. **Debounced Server Verification**: A `watch(selectedOptionIds, ...)` resets a `180 ms` timer and calls `calculatePrice(props.product.id, ids)` via [`useProducts.ts`](../frontend/app/composables/useProducts.ts), sending `POST /api/v1/products/{id}/calculate-price`.
4. **Query Dispatch & Split-Query Load**: [`ProductsController.CalculatePrice`](../backend/src/ProductCatalog.Api/Controllers/ProductsController.cs#L64-L76) sends `CalculateProductPriceQuery` through `LoggingBehavior` and `ValidationBehavior` (`CalculateProductPriceQueryValidator` ensures `ProductId` is non-empty and `SelectedOptionIds` is non-null). [`CalculateProductPriceQueryHandler`](../backend/src/ProductCatalog.Application/Features/Products/Queries/CalculateProductPrice/CalculateProductPriceQueryHandler.cs) loads the product via `GetByIdWithOptionsAsync(id, asTracking: false)`.
5. **Domain Pricing Engine ([`Product.CalculateFinalPrice`](../backend/src/ProductCatalog.Domain/Entities/Product.cs#L116-L194))**:
   - Deduplicates `selectedOptionIds` into a `HashSet<Guid>`.
   - Builds a lookup of only non-removed, active options belonging to non-removed, active groups. Any selected ID outside this lookup throws `DomainValidationException`.
   - Verifies that every active `IsRequired` group has at least one selected option, and every active `SingleSelect` group has at most one selected option.
   - Calls `option.CalculateDelta(BasePrice.Amount)` for each selected option (`FixedAmount` rounds `PriceAdjustmentAmount`; `Percentage` rounds `BasePrice.Amount * (PriceAdjustmentAmount / 100m)` using `MidpointRounding.AwayFromZero`).
   - Sums `ComputedDelta`, adds to `BasePrice.Amount`, rounds to 2 decimal places, and clamps with `Math.Max(0m, ...)` so discounts never push the final price below zero.
6. **Verified Summary Render**: [`ProductMappings.ToResponse`](../backend/src/ProductCatalog.Application/Mappings/ProductMappings.cs#L99-L115) converts `PriceCalculationResult` into `CalculateProductPriceResponse`. The summary panel switches from *"Verifying price..."* to *"Verified price"* and displays `serverPricing.finalPrice`.

---

### Flow C — Hierarchical Category Tree & Product Filtering Path (Read Path)

```mermaid
sequenceDiagram
    actor Customer
    participant Page as pages/index.vue
    participant CatComp as useCategories.ts
    participant ProdComp as useProducts.ts
    participant CatCtrl as CategoriesController
    participant ProdCtrl as ProductsController
    participant TreeH as GetCategoryTreeQueryHandler
    participant ListH as GetProductsQueryHandler
    participant CatRepo as CategoryRepository
    participant ProdRepo as ProductRepository
    participant Db as SQL Server

    Customer->>Page: Open Storefront (/)
    par Load Category Tree
        Page->>CatComp: fetchTree(false)
        CatComp->>CatCtrl: GET /api/v1/categories/tree?includeInactive=false
        CatCtrl->>TreeH: GetCategoryTreeQuery(false)
        TreeH->>CatRepo: GetAllAsync(includeInactive: false)
        CatRepo->>Db: Single AsSplitQuery for Categories + Products
        TreeH->>TreeH: Dictionary lookup builds tree &<br/>recursive TotalProductCount in O(N)
        TreeH-->>Page: CategoryTreeNodeResponse[]
    and Load Initial Products
        Page->>ProdComp: fetchPaged(onlyActive: true, page: 1, pageSize: 12)
        ProdComp->>ProdCtrl: GET /api/v1/products?...
        ProdCtrl->>ListH: GetProductsQuery
        ListH->>ProdRepo: GetPagedAsync(...)
        ProdRepo->>Db: CountAsync + paged AsSplitQuery
        ListH->>ListH: Map each Product -> ProductListItemResponse<br/>(with GetPriceRange() MinPrice/MaxPrice)
        ListH-->>Page: PagedResult<ProductListItemResponse>
    end

    Customer->>Page: Click parent category (e.g. "Electronics")
    Page->>ProdComp: fetchPaged(categoryId, includeSubCategories: true)
    ProdComp->>ProdCtrl: GET /api/v1/products?categoryId=...&includeSubCategories=true
    ProdCtrl->>ListH: GetProductsQuery
    ListH->>CatRepo: GetDescendantCategoryIdsAsync(categoryId)
    CatRepo->>Db: Select only (Id, ParentCategoryId)
    CatRepo-->>ListH: HashSet<Guid> { root + all descendants }
    ListH->>ProdRepo: GetPagedAsync(categoryIds, ...)
    ProdRepo->>Db: WHERE CategoryId IN (...) + Sort + Skip/Take
    ProdRepo-->>ListH: (Items, TotalCount)
    ListH-->>Page: PagedResult<ProductListItemResponse>
    Page-->>Customer: Render filtered ProductCard grid & UPagination
```

#### Step-by-Step Walkthrough

1. **Category Tree Load ([`pages/index.vue`](../frontend/app/pages/index.vue))**: On initial render, `useAsyncData('storefront-category-tree', () => fetchTree(false))` calls `GET /api/v1/categories/tree?includeInactive=false`.
2. **O(N) In-Memory Tree Assembly ([`GetCategoryTreeQueryHandler.cs`](../backend/src/ProductCatalog.Application/Features/Categories/Queries/GetCategoryTree/GetCategoryTreeQueryHandler.cs))**:
   - [`CategoryRepository.GetAllAsync`](../backend/src/ProductCatalog.Infrastructure/Persistence/Repositories/CategoryRepository.cs#L11-L31) executes a single `AsNoTracking().AsSplitQuery()` query loading active categories, `ParentCategory`, and `Products` ordered by `DisplayOrder`, then `Name`.
   - The handler groups children into a `Dictionary<Guid, List<Category>>` by `ParentCategoryId` and recursively calls `BuildNode(...)` from the root categories—computing both `ProductCount` (direct active products) and `TotalProductCount` (direct + all descendant categories) with zero N+1 queries.
3. **Selecting a Parent Category & Resolving Descendants**: When a customer clicks a parent category like **Electronics** in [`CategoryTreeSidebar.vue`](../frontend/app/components/catalog/CategoryTreeSidebar.vue), `selectedCategoryId` updates and `useAsyncData('storefront-products', ...)` triggers `GET /api/v1/products?categoryId=...&includeSubCategories=true`.
4. **Descendant Expansion ([`GetProductsQueryHandler.cs`](../backend/src/ProductCatalog.Application/Features/Products/Queries/GetProducts/GetProductsQueryHandler.cs))**:
   - When `IncludeSubCategories` is `true`, the handler calls [`CategoryRepository.GetDescendantCategoryIdsAsync`](../backend/src/ProductCatalog.Infrastructure/Persistence/Repositories/CategoryRepository.cs#L68-L104), which fetches only `(Id, ParentCategoryId)` pairs and performs a breadth-first traversal (`Queue<Guid>`) to return the selected category ID plus every child and grandchild ID.
5. **Filtered, Sorted, Paginated Query ([`ProductRepository.GetPagedAsync`](../backend/src/ProductCatalog.Infrastructure/Persistence/Repositories/ProductRepository.cs#L46-L112))**:
   - Applies active status filters, `categoryIds.Contains(p.CategoryId)`, case-insensitive search across `Title` and `Description`, and `BasePrice.Amount` min/max bounds.
   - Executes `CountAsync`, applies sorting (`price_asc`, `price_desc`, `title_asc`, or default `newest` by `CreatedAtUtc DESC`), and fetches the page slice with `Skip` / `Take` and `AsSplitQuery()`.
6. **Price Range Mapping & UI Render**: [`ProductMappings.ToListItemResponse`](../backend/src/ProductCatalog.Application/Mappings/ProductMappings.cs#L10-L30) computes `(minPrice, maxPrice)` via `product.GetPriceRange()` so each [`ProductCard.vue`](../frontend/app/components/catalog/ProductCard.vue) shows both the base price and configured range alongside `UPagination`.

---

### Flow D — Validation & Domain Error Path (Unhappy Path)

```mermaid
sequenceDiagram
    actor User
    participant UI as Vue Component / Page
    participant ApiUtil as useApi.ts (extractApiError)
    participant Ctrl as API Controller
    participant Pipe as ValidationBehavior
    participant Handler as Command / Query Handler
    participant Ex as GlobalExceptionHandler

    User->>UI: Submit invalid input or conflicting operation
    UI->>Ctrl: HTTP Request (POST / PUT / DELETE)
    alt FluentValidation failure
        Ctrl->>Pipe: sender.Send(command/query)
        Pipe-->>Ex: throws FluentValidation.ValidationException
        Ex-->>Ctrl: 400 ValidationProblemDetails (errors dictionary)
    else Domain rule failure (e.g. missing required option, category cycle)
        Ctrl->>Handler: sender.Send(command/query)
        Handler-->>Ex: throws DomainValidationException
        Ex-->>Ctrl: 400 ProblemDetails / ValidationProblemDetails
    else Missing entity
        Handler-->>Ex: throws EntityNotFoundException
        Ex-->>Ctrl: 404 ProblemDetails ("Resource Not Found")
    else Duplicate slug or non-empty category delete
        Handler-->>Ex: throws ConflictException
        Ex-->>Ctrl: 409 ProblemDetails ("Conflict")
    end
    Ctrl-->>ApiUtil: Non-2xx HTTP response with ProblemDetails JSON
    ApiUtil->>ApiUtil: extractApiError() reads errors[] -> detail -> title
    ApiUtil-->>UI: Human-readable error message
    UI-->>User: Displays UToast notification or inline UAlert
```

#### Concrete Failure Examples in This Codebase

1. **Missing Required Option Group (`POST /api/v1/products/{id}/calculate-price`)**: If a required `SingleSelect` group (like `Quality Grade`) has no selected option ID in `selectedOptionIds`, `Product.CalculateFinalPrice(...)` throws `DomainValidationException("Option group 'Quality Grade' is required.")`. `GlobalExceptionHandler` returns `400 Bad Request` with `Title = "Domain Validation Failed"` and that exact `Detail`.
2. **Circular Category Reference (`PUT /api/v1/categories/{id}`)**: If someone attempts to set `ParentCategoryId` to the category's own `Id` or one of its descendants, `UpdateCategoryCommandHandler` checks `GetDescendantCategoryIdsAsync` and throws `DomainValidationException("Cannot move a category under one of its own subcategories.")` -> `400 Bad Request`.
3. **Deleting a Non-Empty Category (`DELETE /api/v1/categories/{id}`)**: If the category still has active subcategories (`HasActiveChildrenAsync`) or active products (`HasActiveProductsAsync`), `DeleteCategoryCommandHandler` throws `ConflictException` -> `409 Conflict`.
4. **Input Validation Failure (`CreateProductCommandValidator` / `CreateCategoryCommandValidator`)**: Empty titles, negative prices, non-3-letter currency codes, or duplicate option names inside a group are caught in `ValidationBehavior` before any repository runs, returning `400 Bad Request` with a structured `errors` map (`ValidationProblemDetails`).
5. **Frontend Extraction ([`useApi.ts`](../frontend/app/composables/useApi.ts#L3-L39))**: `extractApiError` checks `problem.errors` first (joining field-level messages), falls back to `problem.detail`, then `problem.title`, so both inline `<UAlert>` banners and `useToast()` notifications always show an actionable reason.

---

## 3. Complete API Endpoint Reference

All endpoints are rooted at `/api/v1` (plus `/health`, `/openapi/v1.json`, and `/scalar/v1` in Development).

### Categories (`CategoriesController` — `/api/v1/categories`)

| Method | Route | Query / Body Parameters | Success | Error Status Codes |
| :--- | :--- | :--- | :--- | :--- |
| `GET` | `/api/v1/categories/tree` | Query: `includeInactive` (`bool`, default `false`) | `200 OK` (`IReadOnlyList<CategoryTreeNodeResponse>`) | — |
| `GET` | `/api/v1/categories` | Query: `includeInactive` (`bool`, default `false`) | `200 OK` (`IReadOnlyList<CategoryResponse>`) | — |
| `GET` | `/api/v1/categories/{id:guid}` | Route: `id` (`Guid`) | `200 OK` (`CategoryResponse`) | `404 Not Found` |
| `POST` | `/api/v1/categories` | Body: `CreateCategoryRequest` (`Name`, `Description`, `ParentCategoryId`, `DisplayOrder`, `IsActive`) | `201 Created` (`CategoryResponse`) | `400 Bad Request`, `404 Not Found` (parent missing), `409 Conflict` (duplicate slug) |
| `PUT` | `/api/v1/categories/{id:guid}` | Route: `id` (`Guid`); Body: `UpdateCategoryRequest` | `200 OK` (`CategoryResponse`) | `400 Bad Request` (validation / cycle), `404 Not Found`, `409 Conflict` (duplicate slug) |
| `PATCH` | `/api/v1/categories/{id:guid}/status` | Route: `id` (`Guid`); Body: `ToggleStatusRequest` (`IsActive`) | `204 No Content` | `404 Not Found` |
| `DELETE` | `/api/v1/categories/{id:guid}` | Route: `id` (`Guid`) | `204 No Content` | `404 Not Found`, `409 Conflict` (has subcategories or products) |

### Products (`ProductsController` — `/api/v1/products`)

| Method | Route | Query / Body Parameters | Success | Error Status Codes |
| :--- | :--- | :--- | :--- | :--- |
| `GET` | `/api/v1/products` | Query: `search`, `categoryId`, `includeSubCategories` (`true`), `minPrice`, `maxPrice`, `onlyActive` (`true`), `isActive` (`bool?`), `sortBy` (`newest` \| `price_asc` \| `price_desc` \| `title_asc`), `page` (`1`), `pageSize` (`12`, clamped `1..100`) | `200 OK` (`PagedResult<ProductListItemResponse>`) | `400 Bad Request` |
| `GET` | `/api/v1/products/{id:guid}` | Route: `id` (`Guid`) | `200 OK` (`ProductDetailResponse`) | `404 Not Found` |
| `POST` | `/api/v1/products/{id:guid}/calculate-price` | Route: `id` (`Guid`); Body: `CalculateProductPriceRequest` (`SelectedOptionIds`) | `200 OK` (`CalculateProductPriceResponse`) | `400 Bad Request` (invalid/missing required options), `404 Not Found` |
| `POST` | `/api/v1/products` | Body: `CreateProductRequest` (`Title`, `Description`, `BasePrice`, `Currency`, `CategoryId`, `IsActive`, `OptionGroups`) | `201 Created` (`ProductDetailResponse`) | `400 Bad Request`, `404 Not Found` (category missing), `409 Conflict` (duplicate slug) |
| `PUT` | `/api/v1/products/{id:guid}` | Route: `id` (`Guid`); Body: `UpdateProductRequest` (full product + option group reconciliation) | `200 OK` (`ProductDetailResponse`) | `400 Bad Request`, `404 Not Found`, `409 Conflict` (duplicate slug) |
| `PATCH` | `/api/v1/products/{id:guid}/status` | Route: `id` (`Guid`); Body: `ToggleStatusRequest` (`IsActive`) | `204 No Content` | `404 Not Found` |
| `DELETE` | `/api/v1/products/{id:guid}` | Route: `id` (`Guid`) | `204 No Content` | `404 Not Found` |

---

## Further Reading

- Previous: [System Architecture & Repository Anatomy](./architecture.md)
- Next: [Getting Started](./getting-started.md) and [Engineering Guide](./engineering-guide.md)
