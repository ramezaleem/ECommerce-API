# Get order details decisions

- `GET /api/orders/{orderId}` returns details only when both order ID and authenticated user ID match in the repository query. Missing and foreign orders share a 404 response.
- The response uses the order's persisted address and item/price snapshots, not current address or catalog records, so historical details stay stable.
- The endpoint returns monetary breakdown and current order status. Status history remains available through the separate `/history` resource.
