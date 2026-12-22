# Order entity and snapshot decisions

- Orders snapshot recipient/shipping address fields and each product's ID, display name, unit price, quantity, and line total. Historical order reads therefore do not depend on current address or catalog values.
- Order items intentionally have no product foreign key, preserving order history if catalog records are later removed. Orders reference the owning user with delete restricted; order items cascade only from their order.
- Amounts use `decimal(18,2)`. The subtotal must match the item snapshots, discount cannot exceed subtotal, and total is derived from subtotal minus discount plus shipping, tax, and service charge.
- New orders start `PendingPayment`; only that state can transition to confirmed, payment failed, or cancelled. Payment provider state and currency are omitted until those models and policies are defined.
