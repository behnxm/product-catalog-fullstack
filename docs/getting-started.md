# Getting Started

This guide walks through everything you need to run the full stack locally, connect to your own SQL Server instance if you prefer not to use Docker, run release builds and EF Core migrations, and troubleshoot common setup hiccups.

---

## 1. Prerequisites & Version Verification

Make sure the following tools are installed on your machine:

| Tool | Required Version | Purpose |
| :--- | :--- | :--- |
| **.NET SDK** | `11.0.x` | Builds and runs `ProductCatalog.sln` (`net11.0` target framework) |
| **Node.js & pnpm** | Node `20+` / `22+` and `pnpm` | Installs dependencies and runs the Nuxt 4 + Vue 3 frontend |
| **Docker** *(recommended)* | Docker Desktop or Docker Engine | Runs the `mcr.microsoft.com/mssql/server:2022-latest` container |
| **SQL Server / LocalDB** *(optional)* | SQL Server 2019+ or LocalDB | Alternative to Docker if you already run SQL Server locally |

Verify your installed versions before starting:

```bash
dotnet --version
node --version
pnpm --version
docker --version
```

---

## 2. Way 1 — Recommended Local Setup (Docker SQL Server + Local Backend + Local Frontend)

### Step 1: Start SQL Server with Docker Compose

From the repository root, start the SQL Server 2022 container defined in [`docker-compose.yml`](../docker-compose.yml):

```bash
docker compose up -d
```

Check that the `product-catalog-sqlserver` container is `healthy` before starting the API (the container has a 20-second `start_period` and healthcheck on port `1433`):

```bash
docker compose ps
```

### Step 2: Run the Backend API

From the `backend/` directory:

```bash
cd backend
dotnet restore ProductCatalog.sln
dotnet run --project src/ProductCatalog.Api/ProductCatalog.Api.csproj
```

If you want automatic rebuilds while editing C# files, use `dotnet watch`:

```bash
dotnet watch --project src/ProductCatalog.Api/ProductCatalog.Api.csproj
```

#### What Happens Automatically on Startup in Development

When `ASPNETCORE_ENVIRONMENT` is `Development` (set by [`launchSettings.json`](../backend/src/ProductCatalog.Api/Properties/launchSettings.json)) and the app is not running under EF design-time tooling (`!EF.IsDesignTime`), [`Program.cs`](../backend/src/ProductCatalog.Api/Program.cs#L69-L77) automatically executes:

1. `await dbContext.Database.MigrateAsync()` — creates `ProductCatalogDb` and applies all pending migrations (including [`20261217170554_InitialCreate.cs`](../backend/src/ProductCatalog.Infrastructure/Persistence/Migrations/20261217170554_InitialCreate.cs)).
2. `await seeder.SeedAsync()` — runs the idempotent [`DatabaseSeeder`](../backend/src/ProductCatalog.Infrastructure/Persistence/Seeding/DatabaseSeeder.cs). If the `Categories` table is empty, it inserts a 3-level category tree (11 categories across Electronics, Home & Kitchen, and Office Furniture) and 8 configurable products with Quality Grade, Warranty, and Add-on option groups.

### Step 3: Run the Frontend

Open a second terminal at the repository root and start the Nuxt dev server:

```bash
cd frontend
pnpm install
pnpm dev
```

### Local Service URLs

| Surface | URL | Notes |
| :--- | :--- | :--- |
| **Storefront** | `http://localhost:3000` | Public catalog browser & dynamic product configurator |
| **Admin Console** | `http://localhost:3000/admin` | Overview dashboard, category tree CRUD, product editor |
| **Backend API Base** | `http://localhost:5050/api/v1` | REST endpoints (`/categories`, `/products`) |
| **HTTPS Backend Profile** | `https://localhost:7050` | Available when launching with `--launch-profile https` |
| **Scalar OpenAPI Docs** | `http://localhost:5050/scalar/v1` | Interactive API explorer (Development only) |
| **OpenAPI JSON Spec** | `http://localhost:5050/openapi/v1.json` | Raw OpenAPI document (Development only) |
| **Health Check** | `http://localhost:5050/health` | ASP.NET Core health check endpoint |

---

## 3. Way 2 — Using an Existing Local SQL Server or LocalDB (Without Docker)

By default, [`appsettings.Development.json`](../backend/src/ProductCatalog.Api/appsettings.Development.json) points `ConnectionStrings:DefaultConnection` to `Server=localhost,1433;Database=ProductCatalogDb;User Id=sa;Password=YourStrong!Passw0rd;TrustServerCertificate=True;Encrypt=False;`.

If you already run SQL Server or SQL Server LocalDB locally, override `ConnectionStrings:DefaultConnection` without modifying tracked files using any of these three methods:

### Option A: `dotnet user-secrets` (Recommended for .NET Development)

```bash
cd backend/src/ProductCatalog.Api
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\MSSQLLocalDB;Database=ProductCatalogDb;Trusted_Connection=True;TrustServerCertificate=True;"
```

### Option B: Environment Variable

In PowerShell:

```powershell
$env:ConnectionStrings__DefaultConnection = "Server=localhost;Database=ProductCatalogDb;Trusted_Connection=True;TrustServerCertificate=True;"
dotnet run --project backend/src/ProductCatalog.Api/ProductCatalog.Api.csproj
```

In Bash:

```bash
ConnectionStrings__DefaultConnection="Server=localhost;Database=ProductCatalogDb;Trusted_Connection=True;TrustServerCertificate=True;" \
  dotnet run --project backend/src/ProductCatalog.Api/ProductCatalog.Api.csproj
```

### Option C: Git-Ignored `appsettings.Local.json`

Notice that [`.gitignore`](../.gitignore#L10-L11) ignores `appsettings.Local.json` and `appsettings.*.Local.json`. If you load a local config file or use user secrets/environment variables, your credentials stay completely out of Git history.

---

## 4. Way 3 — Production-Like Build & Verification Commands

### Backend Release Build

```bash
cd backend
dotnet build ProductCatalog.sln -c Release
```

### Running EF Core Migrations Manually

If you modify entities or configurations—or target a staging/production database where automatic startup migrations do not run—use the `dotnet-ef` CLI from `backend/`:

```bash
# Install the EF Core CLI tool once if needed
dotnet tool install --global dotnet-ef

# Add a new migration after changing entity configurations
dotnet ef migrations add <MigrationName> --project src/ProductCatalog.Infrastructure --startup-project src/ProductCatalog.Api --output-dir Persistence/Migrations

# Apply migrations to the target database
dotnet ef database update --project src/ProductCatalog.Infrastructure --startup-project src/ProductCatalog.Api
```

### Frontend Typecheck, Production Build & Preview

From `frontend/`:

```bash
pnpm typecheck
pnpm build
pnpm preview
```

If your backend API runs on a different host or port in another environment, override `NUXT_PUBLIC_API_BASE` (defined in [`nuxt.config.ts`](../frontend/nuxt.config.ts#L6-L10)) before running or building:

```bash
NUXT_PUBLIC_API_BASE="https://api.example.com/api/v1" pnpm preview
```

---

## 5. Quick 2-Minute Walkthrough to Explore the App

Once both servers are running, try this quick tour to see every core feature in action:

1. **Browse & Filter on `/`**: Open `http://localhost:3000`. Click **Electronics** in the category sidebar—notice it shows products from *Electronics* as well as nested subcategories (*Computers & Tablets*, *Laptops*, *Mechanical Keyboards*, *Audio & Headphones*, *Studio Headphones*). Toggle **Include subcategories** off at the bottom of the sidebar to limit results to direct matches only.
2. **Test Dynamic Pricing on `/products/[id]`**: Click **ProBook Studio 16 Workstation**. Switch the **Quality Grade** to *Grade 2 — Open Box / Minor Cosmetic* (`-$140.00`), pick *24-Month Gold Replacement Warranty* (`+$169.00`), and toggle *Express Priority Protection (+8%)* (`+$119.92`). Watch the breakdown update instantaneously and confirm with a green **Verified price** badge from `POST /api/v1/products/{id}/calculate-price`.
3. **Manage the Hierarchy on `/admin/categories`**: Navigate to `http://localhost:3000/admin/categories`. Click **Subcategory** on an existing node to create a nested child, or try editing a parent category—the modal prevents selecting a category as its own parent, and the backend blocks deeper cycles and non-empty deletions.
4. **Build a Custom Product on `/admin/products/create`**: Open `http://localhost:3000/admin/products/create`. Click **+ Quality Grade Preset** and **+ Warranty Preset**, adjust amounts, watch the **Live Pricing Preview** recalculate min/max prices, and save.
5. **Inspect Endpoints in Scalar**: Visit `http://localhost:5050/scalar/v1` to browse the OpenAPI schema and send test requests directly from your browser.

---

## 6. Troubleshooting Guide

| Symptom | Likely Cause | Fix |
| :--- | :--- | :--- |
| Backend crashes or hangs on startup with SQL connection errors | SQL Server container is still initializing its initial databases | Check `docker compose ps` until status is `healthy`. [`Infrastructure/DependencyInjection.cs`](../backend/src/ProductCatalog.Infrastructure/DependencyInjection.cs#L30-L33) enables `EnableRetryOnFailure(5, 10s)` for transient errors, so restarting the API after SQL Server finishes booting resolves it. |
| Docker fails to bind port `1433`, or API/Nuxt fails on `5050` / `3000` | Another local SQL Server instance or dev server already owns the port | Stop the conflicting local service, or adjust the host port in `docker-compose.yml` (`"1434:1433"` + update connection string), `launchSettings.json`, or pass `PORT=3001 pnpm dev`. |
| `dotnet ef` fails with *"No executable found matching command dotnet-ef"* | The global EF Core CLI tool is not installed | Run `dotnet tool install --global dotnet-ef` (or `dotnet tool update --global dotnet-ef`). |
| Frontend displays *"Unable to load products"* with a CORS error in DevTools | Frontend origin differs from `CorsAllowedOrigins` in `appsettings.json` | [`appsettings.json`](../backend/src/ProductCatalog.Api/appsettings.json#L9-L12) allows `http://localhost:3000` and `http://127.0.0.1:3000`. Add your custom origin under `CorsAllowedOrigins` if running Nuxt on another port or host. |
| IDE shows red squiggles for `AddMediator` or handler registration after pulling/editing commands | `Mediator.SourceGenerator` generated files are stale in `obj/` | Run `dotnet build backend/ProductCatalog.sln --no-incremental` and reload/restart the C# language server in your IDE. |

---

## Further Reading

- [System Architecture & Repository Anatomy](./architecture.md)
- [Data Model & End-to-End Request Lifecycle](./data-workflow.md)
- [Engineering Guide & Design Decisions](./engineering-guide.md)
