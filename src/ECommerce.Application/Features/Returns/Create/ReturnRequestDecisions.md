# Return request decisions

- Customers may request returns only for their own Delivered orders. Pending, payment-failed, cancelled, and not-yet-delivered orders are not eligible.
- Requests identify order-item IDs and positive quantities. The server snapshots product name and unit price from the order; clients cannot alter those values.
- Pending, approved, and completed request quantities count against the purchased quantity. Rejected requests do not. The serializable transaction checks existing requests and inserts the new request atomically, preventing overlapping requests from exceeding the purchased quantity.
- Creating a request does not refund money, change order state, or restore inventory. Those actions require a later admin decision/return-processing task.
- Each request can contain an order item once; database uniqueness enforces this in addition to request validation.
- Return item rows carry the parent order ID and use composite foreign keys to both the return request and original order item. This makes it impossible to attach an item from a different order even if a write bypasses the application repository.
