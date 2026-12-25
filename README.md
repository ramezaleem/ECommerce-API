# E-Commerce API

<p align="center">
  <strong>A secure, modular REST API for a modern e-commerce platform.</strong><br />
  Built with ASP.NET Core 8, Entity Framework Core, and SQL Server.
</p>

<p align="center">
  <img alt=".NET 8" src="https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet&logoColor=white" />
  <img alt="ASP.NET Core" src="https://img.shields.io/badge/ASP.NET%20Core-Web%20API-512BD4" />
  <img alt="SQL Server" src="https://img.shields.io/badge/Database-SQL%20Server-CC2927?logo=microsoftsqlserver&logoColor=white" />
  <img alt="Tests" src="https://img.shields.io/badge/Tests-xUnit-512BD4" />
</p>

## Overview

E-Commerce API is the backend for an online store. It provides the core workflows needed to manage a catalog, customer accounts, shopping carts, orders, inventory, payments, and post-purchase support through a documented HTTP API.

The solution uses a clean, layered structure: the API handles HTTP concerns, the Application layer owns use cases, the Domain layer models business rules, and Infrastructure connects those workflows to SQL Server and external services.

## Features

- **Identity and access** — registration, login, Google sign-in, email verification, JWT access tokens, refresh-token rotation, logout, and role-based authorization.
- **Customer account** — profile management, address book, and saved payment methods.
- **Product catalog** — category and product administration, paginated search and sorting, product details, featured products, and new arrivals.
- **Shopping** — customer carts, cart item management, wishlist operations, and a documented guest-cart policy.
- **Checkout and orders** — checkout validation, price snapshots, coupon discounts, order history, cancellation, and administrative status transitions.
- **Inventory** — stock validation and deduction, concurrency protection, and inventory transaction audit records.
- **Coupons** — administration, usage tracking, and duplicate-use protection.
- **Reviews and returns** — verified-purchase reviews, moderation, return requests, return decisions, refund calculation, and stock-restoration audit.
- **Payments** — payment transaction lifecycle, a gateway adapter, signed and idempotent webhooks, refunds, and reconciliation support.
- **Operations** — structured request and business-transition logs, correlation IDs, validation, ProblemDetails responses, Swagger documentation, and owner-scoped SignalR order updates.

## Architecture

```text
ECommerce.API            HTTP endpoints, auth, Swagger, middleware, SignalR
        │
        ▼
ECommerce.Application   Use cases, contracts, validation, service abstractions
        │
        ▼
ECommerce.Domain        Entities and business rules
        ▲
        │
ECommerce.Infrastructure SQL Server persistence, identity, email, payments
```

### Solution layout

```text
src/
├── ECommerce.API/             ASP.NET Core API and controllers
├── ECommerce.Application/     Features, contracts, and application services
├── ECommerce.Domain/          Domain entities and rules
└── ECommerce.Infrastructure/  EF Core, SQL Server, and external adapters
tests/
├── ECommerce.ApiTests/         API and application behavior tests
├── ECommerce.IntegrationTests/ Integration and endpoint tests
└── ECommerce.UnitTests/        Focused unit tests
```

## Technology

| Area | Technology |
| --- | --- |
| Runtime and API | .NET 8, ASP.NET Core Web API |
| Persistence | Entity Framework Core 8, SQL Server |
| Authentication | JWT Bearer, role and policy authorization |
| Validation and API docs | FluentValidation, Swagger / OpenAPI |
| Realtime updates | ASP.NET Core SignalR |
| Testing | xUnit, ASP.NET Core `WebApplicationFactory`, SQL Server integration tests |

## Getting started

### Prerequisites

- .NET 8 SDK
- SQL Server instance and permission to create or update the application database
- Git

### 1. Clone and restore

```bash
git clone https://github.com/ramezaleem/E-Commerce-API.git
cd E-Commerce-API
dotnet restore ECommerce.API.sln
```

### 2. Configure local settings

Keep connection strings and signing keys in .NET User Secrets or environment variables. The API validates its JWT configuration at startup. Set a signing key with at least 32 UTF-8 bytes, plus an issuer and audience.

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<your SQL Server connection string>" --project src/ECommerce.API/ECommerce.API.csproj
dotnet user-secrets set "Jwt:Key" "<a new random signing key with at least 32 UTF-8 bytes>" --project src/ECommerce.API/ECommerce.API.csproj
dotnet user-secrets set "Jwt:Issuer" "ECommerce.API.Local" --project src/ECommerce.API/ECommerce.API.csproj
dotnet user-secrets set "Jwt:Audience" "ECommerce.Client.Local" --project src/ECommerce.API/ECommerce.API.csproj
```

Environment variables can be used instead. ASP.NET Core maps double underscores to configuration sections, for example `Jwt__Key` and `ConnectionStrings__DefaultConnection`.

Email verification requires SMTP configuration under `Email` (`SmtpHost`, `SmtpPort`, `Username`, `Password`, and `FromAddress`). Configure Google authentication and payment gateway settings only when those integrations are needed. The payment gateway is disabled by default; when enabled, it requires an HTTPS provider URL and credentials supplied outside source control.

### 3. Apply database migrations

```bash
dotnet ef database update \
  --project src/ECommerce.Infrastructure/ECommerce.Infrastructure.csproj \
  --startup-project src/ECommerce.API/ECommerce.API.csproj \
  --context ApplicationDbContext
```

### 4. Run the API

```bash
dotnet run --project src/ECommerce.API/ECommerce.API.csproj
```

Swagger UI is enabled in the Development environment. Authenticated operations use a JWT bearer token. Order updates are available through the `/hubs/orders` SignalR hub.

## API areas

| Area | Route prefix |
| --- | --- |
| Authentication | `/api/auth` |
| Catalog | `/api/products`, `/api/categories` |
| Cart and wishlist | `/api/cart`, `/api/wishlist` |
| Checkout and orders | `/api/checkout`, `/api/orders` |
| Reviews and returns | `/api/reviews`, `/api/return-requests` |
| Payments | `/api/payments` |
| Realtime order updates | `/hubs/orders` |

Use the Swagger document in Development for the complete endpoint list, request models, authorization requirements, and response codes.

## Testing

Unit and API tests can be run with:

```bash
dotnet test ECommerce.API.sln
```

The SQL Server integration tests require an accessible SQL Server instance. Set `ECOMMERCE_TEST_SQLSERVER` to its server name before running the suite. The tests create uniquely named databases and remove them after execution; use a test server, not a production database.

PowerShell example:

```powershell
$env:ECOMMERCE_TEST_SQLSERVER = "localhost"
dotnet test ECommerce.API.sln
```

## Security notes

- Never commit connection strings, JWT signing keys, SMTP passwords, payment API keys, or webhook secrets.
- Use a new, randomly generated JWT signing key for each environment.
- Use HTTPS for deployed environments and payment provider endpoints.
- Keep database credentials and integration secrets in a secret store or environment variables.

## Project status

This repository contains the backend API and its automated tests. External provider credentials and a configured SQL Server are required for the corresponding integrations and database-backed workflows.
