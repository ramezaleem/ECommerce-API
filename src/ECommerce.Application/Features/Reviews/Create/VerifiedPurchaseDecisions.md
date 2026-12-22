# Verified purchase decisions

- A review is verified when the authenticated owner has an order containing that product and the order has reached `Confirmed`, `Processing`, `Shipped`, or `Delivered`.
- Pending payment, payment failed, cancelled orders, orders owned by someone else, and products absent from the order are rejected.
- Verification is an application service backed by a direct query over Orders and OrderItems. No database trigger exists or is added: this invariant spans related rows and order state, while the database foreign keys protect referenced rows and the unique review index protects duplicate reviews.
- Eligible order states are monotonic in the current domain workflow: unpaid orders cannot become eligible without payment confirmation, and eligible orders cannot transition back to cancellation or payment failure. The review creation query therefore rechecks current committed order evidence immediately before inserting the review.
