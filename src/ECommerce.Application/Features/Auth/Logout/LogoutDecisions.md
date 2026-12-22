# Logout decision

Logout revokes the presented active refresh token only; it is idempotent for expired, unknown, and already revoked tokens. Previously issued access JWTs remain valid until expiry. The endpoint accepts the refresh token as a bearer-like secret and never logs or persists its raw value.
