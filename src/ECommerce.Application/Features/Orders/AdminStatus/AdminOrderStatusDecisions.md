# Admin order status transition decisions

- Admin fulfillment transitions are deliberately one-way: `Confirmed -> Processing -> Shipped -> Delivered`. The current payment model has no refund flow, so admins cannot confirm payment, mark payment failure, or cancel a confirmed/failed order here.
- The target status is validated against supported fulfillment states and the domain enforces the exact next step. Skipped, repeated, and backward transitions return a conflict.
- Every admin transition records the authenticated admin user ID on the order status history entry. The history actor is nullable for system-originated transitions and has a restrictive user FK.
- Order updates run in a serializable transaction and use the order concurrency token. A concurrent status update cannot silently overwrite the recorded transition.
- Request target validation is handled by the shared API validation pipeline and returns 400; a valid but out-of-sequence transition returns 409.
