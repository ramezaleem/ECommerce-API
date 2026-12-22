# Get my orders decisions

- `GET /api/orders` returns summary rows for the authenticated user's orders only. Ownership is applied in the database query, not as post-filtering.
- Results are ordered by creation time descending, then order ID descending for stable pagination when timestamps match.
- Pagination defaults to page 1 with 20 rows and caps page size at 100. An empty result is a successful response with zero total pages and an empty list.
- The list exposes order ID, current status, creation time, total, and item count. Address and full item details remain in the order detail scope.
