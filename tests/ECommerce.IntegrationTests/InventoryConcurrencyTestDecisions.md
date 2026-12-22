# Inventory concurrency test decisions

- The unit scenario runs 100 simultaneous quantity-one reservations against 23 units and requires exactly 23 successes, 77 insufficient-stock results, and a final stock of zero.
- The integration project verifies the SQL Server EF model has the product concurrency token, non-negative stock check constraint, order concurrency token, and unique per-order/product/reason inventory audit key.
- No SQL Server instance or connection string is available in this environment, so the integration test validates relational mapping while the concurrent execution scenario uses a thread-safe repository test double. A live SQL Server race test remains an environment-dependent follow-up.
