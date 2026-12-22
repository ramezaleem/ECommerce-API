# Tax, shipping, and service charge policy decisions

- The project has no tax jurisdiction table, shipping provider/quote, currency, or approved fee rates. The application does not invent commercial rates; `OrderChargesPolicy.NoCharges` is the explicit zero-rate baseline until trusted configuration supplies an approved policy.
- Policies can specify a tax percentage, flat shipping fee, optional free-shipping subtotal threshold, and fixed plus percentage service charge.
- Tax and service charge are calculated on merchandise subtotal after discount. Shipping, tax, and service charge are treated as non-taxable to avoid recursively taxing charges without an approved jurisdiction rule.
- All monetary inputs and outputs use decimal with two-place rounding away from zero. Rates allow up to four decimal places and must be between 0 and 100. Discount cannot exceed subtotal.
- A policy must be selected by trusted server-side configuration/provider; request data must not select or override rates. This task adds calculation only and does not configure jurisdiction rates or shipping quotes.
