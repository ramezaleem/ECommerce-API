# JWT validation decisions

The API validates HMAC-SHA256 signatures, configured issuer and audience, required expiration, and lifetime. A 30-second clock skew is allowed for small clock differences. JWT configuration is validated at application startup; `Jwt:Key` must contain at least 32 UTF-8 bytes and must come from environment/secret storage rather than source control.

Only tokens carrying `token_use=access` are accepted by the bearer scheme. The refresh JWT returned by login is intentionally rejected on protected API routes. Refresh rotation and revocation storage are not part of this task.
