# Stock deduction decisions

- Order creation deducts stock immediately using an atomic conditional update that succeeds only for an active product with enough quantity. The update also advances the product concurrency version and runs inside the order transaction.
- The database now enforces `StockQuantity >= 0` as a check constraint, protecting the invariant from future write paths that do not use the inventory service.
- Insufficient stock or an unavailable product aborts the whole order transaction, including prior item deductions, order persistence, and cart clearing.
- Cancellation restores the reserved quantity through the same inventory abstraction in its own transaction. Payment-pending stock release timing remains part of later payment lifecycle work.
