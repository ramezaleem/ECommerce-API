# Return stock restoration decisions

- Stock is restored only when an administrator approves a pending return request. Rejection does not change inventory.
- Each returned line increases stock by its requested quantity, even if the product was deactivated after sale. Stock is not allowed to exceed the `int` inventory limit.
- The return decision, conditional stock update, and inventory audit insert share one database transaction. Any line failure or stale decision version rolls the full approval back.
- The audit reason is `ReturnRestock` and each row includes the return request ID. The database unique key makes retries idempotent per return request and product while allowing multiple return requests for one order/product.
- Approval restores physical stock only; refund calculation/payment remains a separate workflow.
