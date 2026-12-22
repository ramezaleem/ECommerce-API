# Order price resolution decisions

- Checkout prices are resolved from the server's current cart snapshot and recalculated through the shared pricing service. Client-supplied amounts are not accepted as inputs.
- Resolution fails for an empty cart or any inactive/out-of-stock item instead of producing a payable total from stale/unavailable data.
- The snapshot preserves product ID, name, unit price, quantity, line total, subtotal, and resolution time so a later order persistence step can store an auditable price snapshot.
- Discount, shipping, and tax are zero because there is no persisted/verified coupon source, shipping quote, tax policy, or currency configuration. This is a pre-order resolution and does not reserve inventory, lock prices, or authorize payment.
