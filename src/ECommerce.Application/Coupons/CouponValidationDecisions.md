# Coupon validation decisions

- The repository has no coupon entity, discount table, redemption records, or previously defined coupon rules. This task therefore adds an Application validation contract and does not add persistence or a database migration.
- Codes are trimmed and compared case-insensitively. Time bounds are inclusive: a coupon is valid exactly at its start and end timestamps. All supplied timestamps must be UTC.
- Validation checks active state, time window, minimum merchandise subtotal, and total redemption limit. It does not reserve or increment a redemption; concurrent usage limits require a transactional checkout persistence design.
- No customer-specific limits, currency, discount amount/type, stacking, taxes, or shipping rules are inferred because those concepts are absent from the current model.
