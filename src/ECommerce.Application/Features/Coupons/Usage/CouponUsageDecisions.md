# Coupon usage recording decisions

- A coupon redemption is reserved atomically when an order is created, including orders still waiting for payment. This prevents orders from oversubscribing a global redemption limit.
- Cancelling a pending-payment order releases the reservation and decrements the coupon counter in the same transaction as inventory restoration and order cancellation. The usage row remains with `Released` status for audit history.
- Each order may have one coupon usage row. The database unique constraint enforces this even if application code is retried.
- Redemption limits are global per coupon. No per-customer limit is implied by the existing coupon model.
- Coupon eligibility is checked against the current order subtotal before discount, then checked again inside the order transaction before recording.
- Payment capture is not implemented in this task. A reservation remains active until cancellation; a later payment lifecycle task should define any additional release/consumption transitions.
