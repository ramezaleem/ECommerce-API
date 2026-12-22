# Discount calculation decisions

- Supports fixed-amount and percentage discounts, since the coupon model does not currently define a discount type or value.
- Percentage values are from 0.01 through 100. Fixed amounts must be positive. Inputs use decimal values with at most two decimal places.
- Discount amounts are rounded to two decimal places using `MidpointRounding.AwayFromZero` and capped at the merchandise subtotal, so the payable merchandise total cannot become negative.
- This calculation does not apply currency conversion, taxes, shipping, product exclusions, or coupon stacking; those rules are not represented in the current data model.
