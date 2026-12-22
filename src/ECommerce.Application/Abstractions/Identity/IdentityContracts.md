# Identity contracts

These contracts define the Application boundary for password hashing, token issuance, and outbound email. They intentionally have no provider implementation or service registration yet: the repository has JWT configuration placeholders but no user/identity entity, credential schema, or account lifecycle rules. Adding a user repository here would invent a persistence contract before those business rules and database objects exist.

Business and security decisions for these contracts:

- Password hashing algorithm and work factor belong to the infrastructure implementation; callers pass plaintext only to the hasher and must not log it or its resulting hash.
- Token signing algorithm, signing key source, audience, issuer, and lifetime remain implementation configuration. Expiry values crossing the Application boundary use UTC `DateTimeOffset`; no access or refresh lifetime is assumed here.
- Token subject includes only an opaque user ID and role labels. Email and other profile data are excluded from token subject by default.
- Email recipient format validation and delivery policy belong to the account/application rules and email provider. Message bodies and one-time links are private and must not be logged.
- No authentication provider or database behavior is registered in this task; concrete adapters can be added after identity persistence and account rules are defined.
