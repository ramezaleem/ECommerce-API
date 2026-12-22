# Coupon management decisions

- Coupons are stored with uppercase normalized codes; accepted code characters are ASCII letters, digits, and hyphen. A unique database index is the final duplicate-code guard.
- Admin can list, inspect, create, update, and deactivate coupons. Updates and deactivation require the current concurrency version; redemption count is not admin-editable.
- Coupons support fixed-amount or percentage discounts. Percentages cannot exceed 100, money is decimal(18,2), validity timestamps are UTC, and the end must be later than the start.
- A null maximum redemption count means unlimited uses. Maximum must be positive when present and cannot be lowered below the already recorded redemption count.
- Checkout revalidates coupon eligibility and reserves usage atomically during order creation. Cancellation releases the reservation while retaining the audit record.
