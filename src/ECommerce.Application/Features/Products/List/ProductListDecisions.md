# Product listing query decision

`GET /api/products` is public and returns active products only when their category is also active. It supports bounded page/page-size pagination, optional text search over product name and description, category, price bounds, stock availability, and deterministic name/ascending-price/descending-price ordering. Default page is 1 with 20 results; page size is capped at 100. The total count and total page count are returned with each page. Search behavior follows the SQL Server database collation; no new currency or ranking semantics are introduced.
