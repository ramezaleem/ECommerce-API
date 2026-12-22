# Cancel order decisions

- Only orders in `PendingPayment` can be cancelled. This is the only state where the current lifecycle guarantees payment has not been confirmed; confirmed and payment-failed orders are rejected until explicit refund/recovery rules exist.
- Cancelling restores the inventory reserved by order creation, changes the status, and appends status history inside one serializable database transaction. A repeated cancellation cannot restore stock twice.
- Orders are looked up by both order ID and authenticated user ID. Missing and foreign orders share a 404 response.
- Order `Version` is an EF concurrency token. The version advances on state changes so competing status writes cannot silently overwrite one another.
