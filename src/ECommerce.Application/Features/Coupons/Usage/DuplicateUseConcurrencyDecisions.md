# Duplicate-use concurrency decisions

- Duplicate use means attempting to attach more than one coupon usage record to the same order. `UX_CouponUsages_OrderId` is the database authority and rejects the duplicate even if concurrent application paths race.
- Coupon usage creation and redemption-count increment run inside the order transaction. If the unique constraint rejects a duplicate usage, the transaction rolls back the order, inventory reservations, cart changes, and counter update together; the API returns a conflict.
- No unique coupon/user restriction was added. Existing coupon rules define a global redemption cap and do not define a per-customer cap; adding one would change the business policy.
