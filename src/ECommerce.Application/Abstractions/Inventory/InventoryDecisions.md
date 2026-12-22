# Inventory abstraction decisions

- `IInventoryService` exposes reserve and release operations. Quantities must be from 1 through 99, matching cart/order item limits; invalid requests are rejected before reaching persistence.
- Return restocking uses a separate operation keyed by return request ID. Its audit rows are idempotent per return request/product and still permit multiple return requests for the same order/product.
- Infrastructure implements each adjustment as a conditional atomic SQL update and advances the product concurrency version. Reserve requires active product state and enough stock; release checks integer capacity and can restore stock for an inactive product.
- Callers that need inventory and another state change to succeed together (order creation/cancellation) must invoke the service inside their existing database transaction. The service intentionally does not open an independent transaction.
- Successful changes write an immutable `InventoryTransactions` row in the same transaction, including signed quantity delta, reason, order, actor, and UTC timestamp. A unique key makes reservation and cancellation release idempotent per order line, and return restock idempotent per return request/product.
- Product/category availability remains checked by the calling workflow. Inventory reservation prevents overselling; it does not replace category or catalog validation.
