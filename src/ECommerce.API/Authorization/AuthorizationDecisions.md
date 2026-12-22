# Authorization decisions

Registered accounts receive only the `Customer` role in login tokens because the current data model has no role assignment or seller/admin onboarding process. `Seller` and `Admin` policies are defined for future use, but no account receives those roles through public registration. The `GET /api/auth/me` endpoint is customer-policy protected and returns only the authenticated subject and role labels.

Role claims are included in access JWTs only. Refresh credentials are opaque and cannot satisfy bearer authorization. Assigning elevated roles requires a trusted administrative workflow and persistence rules, so this task does not invent one.
