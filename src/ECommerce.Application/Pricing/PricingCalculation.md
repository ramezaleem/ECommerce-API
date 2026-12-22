# Pricing calculation decisions

- Prices use `decimal` and follow the product domain rule: 0.01 through 999,999,999, with at most two decimal places.
- Quantities must be positive. Line totals and subtotals are rounded to two decimal places using `MidpointRounding.AwayFromZero`.
- The current product and cart model has no currency, tax, discount, or shipping fields. The service therefore calculates merchandise line totals and subtotal only; it does not infer or apply those amounts.
- Cart reads recalculate display totals in the Application layer. These are estimates based on current product prices and are not persisted or treated as a checkout quote.
