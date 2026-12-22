# Catalog performance inspection

## SQL diagnostics

EF Core command logging is enabled at `Information` only in the Development logging configuration. Query tags identify list, details, highlights, and admin-list SQL in logs. EF sensitive-data logging remains disabled, so logged commands do not include parameter values. Do not enable sensitive-data logging in production.

## Query/index review

- Product details uses exact slug lookup backed by unique `UX_Products_Slug`.
- Category-filtered listing uses `(CategoryId, IsActive)`; `IX_Products_Active_Price`, `IX_Products_Active_Name`, and `IX_Products_Active_Stock` support common active-list sort paths.
- New arrivals uses `(IsActive, CreatedAtUtc)`; featured uses `(IsActive, IsFeatured, CreatedAtUtc)`.
- `Contains` search translates to leading-wildcard predicates and cannot seek these B-tree indexes. Full-text search is deferred because SQL Server full-text capability and language/tokenization requirements are not configured.
- Each new index adds write/storage cost. Recheck usage and actual plans with representative production cardinalities before adding more.

## Local database plan observations

The configured local `ECommerceDB` is reachable, but it is not the schema represented by this API's EF migrations: it has no `__EFMigrationsHistory`, and its `Products` table uses integer `ProductId`, legacy `IsNewArrival`/`CreatedAt` columns, and a different category schema. The API model uses Guid `Id`, slug, and `CreatedAtUtc`; therefore an actual plan for the API-generated SQL cannot be run against this database without first reconciling the schema. No schema or data was changed during inspection.

Estimated plans were collected read-only for equivalent legacy catalog queries. The category-filtered price listing used `IX_Products_Category_Active` for an Index Seek, followed by a Sort on price. The featured/new-arrival query used a Clustered Index Scan and Sort on `CreatedAt` despite an existing legacy featured index. The tables contain about 30 products and 9 categories, so these plans are not representative of production scale. The new EF indexes target the modeled schema; validate their plans after migrations are applied to a matching database.

For a matching schema, enable the actual plan in SSMS or run `SET STATISTICS IO, TIME ON` with SQL captured under the `Catalog.Products.*` tags. Compare plans for category+price sorting, name sorting, stock sorting, new arrivals, and featured products at realistic row counts.
