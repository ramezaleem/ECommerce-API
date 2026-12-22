# Login decisions

Login looks up the normalized email key created by registration, verifies the stored password hash, and returns access and refresh tokens only after verification succeeds. A missing email and a wrong password use the same `InvalidCredentialsException` and 401 response to avoid exposing account existence in response content.

JWT signing requires a nonempty issuer and audience and a signing key of at least 32 UTF-8 bytes. Keep the key outside source control and configure it through environment or secret storage (for example `Jwt__Key`). The repository's checked-in JWT key is intentionally empty, so login returns a generic server error until deployment configuration supplies valid signing settings.

Refresh tokens are opaque random values with a 30-day lifetime; Task 030 persists only their SHA-256 fingerprints and implements rotation/revocation. No role claims or account lockout policy are added because the identity schema has no role or lockout state. The password hasher contract returns a boolean, so the login flow does not currently upgrade hashes that verify with a rehash-needed result.

