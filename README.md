# Product Catalog

I built this full-stack configurable product catalog to demonstrate a clean, production-style architecture combining **.NET 11** on the backend with **Nuxt 4 + Nuxt UI** on the frontend. It supports unlimited-depth hierarchical categories, product-specific configurable option groups (`SingleSelect` and `MultiSelect`), and real-time dynamic pricing backed by domain invariants and SQL Server.

## Key Highlights

- **Clean Architecture (4-Project Backend)**: Strict inward dependency flow across `ProductCatalog.Domain` (zero external packages), `ProductCatalog.Application`, `ProductCatalog.Infrastructure`, and `ProductCatalog.Api`.
- **Dynamic Option Pricing Engine**: Supports required and optional option groups with `FixedAmount` and `Percentage` price adjustments, single-select / multi-select rules, default option resolution, min/max price range calculation, and instant storefront updates verified against the backend API.
- **Hierarchical Categories**: Unlimited-depth adjacency-list category tree with $O(N)$ tree assembly, inclusive subcategory filtering, circular-reference guards, and conflict-safe deletion.
- **EF Core & SQL Server Craftsmanship**: Time-ordered `Guid.CreateVersion7()` keys, global soft-delete query filters paired with `[IsRemoved] = 0` filtered unique indexes, automatic UTC audit timestamps via `AuditableEntityInterceptor`, and split queries (`AsSplitQuery`).
- **Storefront & Admin Console**: Customer-facing catalog and interactive configurator (`/`, `/products/[id]`) alongside a dedicated admin workspace (`/admin`, `/admin/categories`, `/admin/products`).

## Tech Stack

| Layer | Technologies |
| :--- | :--- |
| **Backend API** | .NET 11 (`net11.0`), ASP.NET Core Web API, `Mediator.SourceGenerator` (`3.0.2`), `FluentValidation` (`12.2.0`), OpenAPI + `Scalar.AspNetCore` (`3.5.2`) |
| **Persistence** | Entity Framework Core 11 (`11.0.1`), SQL Server 2022 (`mcr.microsoft.com/mssql/server:2022-latest`), Code-First Migrations |
| **Frontend** | Nuxt `4.7.1`, Vue `3.5`, TypeScript `6.0` (strict mode), Nuxt UI `4.13`, Tailwind CSS v4, Zod `4.6`, Lucide Icons |

## Quick Start

1. **Start SQL Server** from the repository root:

   ```bash
   docker compose up -d
   ```

2. **Run the Backend API** (migrations and sample seeding run automatically in Development):

   ```bash
   cd backend
   dotnet run --project src/ProductCatalog.Api/ProductCatalog.Api.csproj
   ```

3. **Run the Frontend** in a second terminal:

   ```bash
   cd frontend
   pnpm install
   pnpm dev
   ```

Once running, open the **Storefront** at `http://localhost:3000`, the **Admin Console** at `http://localhost:3000/admin`, or explore the API in **Scalar** at `http://localhost:5050/scalar/v1`.

For local SQL Server / LocalDB overrides, build commands, and troubleshooting, see the [Getting Started Guide](./docs/getting-started.md).

## Documentation Index

| Document | What You Will Learn |
| :--- | :--- |
| [`docs/architecture.md`](./docs/architecture.md) | System overview, Clean Architecture dependency rules, complete folder-by-folder anatomy, and core backend/frontend patterns. |
| [`docs/data-workflow.md`](./docs/data-workflow.md) | SQL Server ER diagram, database constraints, end-to-end sequence traces (write, pricing, tree/filtering, error handling), and full API reference. |
| [`docs/getting-started.md`](./docs/getting-started.md) | Prerequisites, Docker and non-Docker setup options, EF Core migration commands, production builds, walkthrough, and troubleshooting. |
| [`docs/engineering-guide.md`](./docs/engineering-guide.md) | Design decisions, trade-offs, EF Core & domain modeling practices, and a 6-step recipe for adding new features. |
