# Checkout contract decisions

- The current solution has cart, address, and tokenized saved payment method models, but no order aggregate, checkout flow, or currency configuration. This task therefore adds only request/response contracts and request validation.
- Shipping address is required. A saved payment method and coupon code are optional so checkout can later support an alternate provider payment flow and orders without coupons.
- The response carries item and monetary snapshots (subtotal, discount, shipping, tax, total) with a status enum. An order service must calculate and persist these values before returning the response.
- No currency code or default currency is added because the current business model does not define one. The checkout implementation must establish currency policy before exposing these amounts to clients.
- Address ownership, payment method ownership, stock reservation, idempotency, payment authorization, and order persistence are intentionally outside this contract task and must be enforced by the checkout implementation.
- The follow-up validation workflow checks address and saved-payment ownership and rechecks cart availability, but it does not reserve stock or authorize payment. Coupon codes are blocked at this stage because no coupon-definition persistence/source exists to verify them safely.
