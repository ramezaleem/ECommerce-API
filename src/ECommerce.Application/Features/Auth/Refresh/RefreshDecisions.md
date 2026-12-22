# Refresh token lifecycle decisions

- Login creates an opaque 256-bit refresh secret and persists only its SHA-256 fingerprint. Raw refresh tokens are returned to the client and never written to logs or the database.
- Each refresh token is single-use. A successful refresh revokes the presented token and stores a replacement in the same family in one serializable SQL transaction.
- Reuse of a rotated token revokes all still-active tokens in that family. Logout revokes the presented active token and is idempotent for unknown, expired, or already revoked values.
- The configured refresh lifetime is 30 days. Expired rows remain for audit/replay detection; cleanup can be added separately.
- Refresh tokens are credentials on the refresh/logout endpoints; access JWT validation rejects them. Access tokens already issued remain valid until their short expiry because access-token revocation is not part of this task.
- The EF migration is added but is not applied to the configured database by this change.
