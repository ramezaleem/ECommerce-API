# Review creation decisions

- Reviews require an authenticated user and an order owned by that user which contains the reviewed product.
- Only paid order states (`Confirmed`, `Processing`, `Shipped`, `Delivered`) qualify. Pending payment, payment failure, and cancellation do not prove a completed purchase.
- A user may create one review per product. A unique database index is the final concurrency guard; duplicate submissions return a conflict.
- Ratings are integers from 1 to 5. Comments are optional, trimmed, and limited to 2000 characters. Editing, deletion, moderation, and review aggregation are outside this create task.
