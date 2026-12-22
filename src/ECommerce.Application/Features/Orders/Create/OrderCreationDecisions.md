# Order creation transaction decisions

- `POST /api/checkout/orders` first runs checkout validation, then the repository opens a SQL Server `Serializable` transaction and re-reads the owned shipping address, cart, active products/categories, current prices, and stock.
- Product stock is decremented with a conditional SQL update (`StockQuantity >= requested quantity`) inside the transaction. If any item is unavailable or loses a stock race, the whole transaction rolls back.
- The transaction stores an order and its address/product/price snapshots, clears the cart, and commits those changes together. A retry after a successful response sees an empty cart.
- Creating an order reserves inventory immediately and leaves it deducted while payment is pending. Payment failure/cancellation stock release and reservation expiry belong to the payment/order lifecycle work that follows.
- No payment is authorized in this transaction. Coupons remain blocked because there is no persisted coupon source. Idempotency keys and retry-safe duplicate request handling are not present in the checkout request contract yet.
