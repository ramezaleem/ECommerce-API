# Refund calculation decisions

- Refundable value is based only on original order-item snapshots. The order discount is allocated across all order items in proportion to each line's original value, with leftover cents assigned by largest fractional remainder and stable item ID ordering.
- For partial returns, the calculator uses prior refunded quantity per order item and cumulative cent rounding. Incremental refunds therefore sum exactly to the item's net value and cannot exceed its remaining quantity.
- Shipping, tax, and service charges are excluded. The current order schema stores these only as order-level totals and does not define which are refundable; this task does not invent that policy.
- This service calculates amounts only. It does not create a payment refund or change return, inventory, or order state. A caller must pass only valid order-owned return items and the prior non-rejected refund quantities.
