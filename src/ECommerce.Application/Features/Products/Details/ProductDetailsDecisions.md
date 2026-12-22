# Product details decision

Public product detail is available at `GET /api/products/{slug}`. The repository returns details only if both the product and category are active; inactive and unknown slugs share the same 404 behavior. The response contains only modeled catalog data: identity, name/slug, description, price, current stock availability/quantity, and category. Product images, variants, reviews, and currency metadata are omitted because the current domain has no corresponding business objects or configured currency.
