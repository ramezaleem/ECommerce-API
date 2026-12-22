# Registration decisions

The repository had no user entity, account lifecycle, or identity database objects before this task. Registration therefore adds one minimal `UserAccounts` aggregate and table containing email, normalized email, a password hash, and UTC creation time. No role, email-confirmed flag, or user profile fields were invented.

- Email is trimmed for storage and normalized with invariant uppercase for lookup. A unique SQL Server index on `NormalizedEmail` is authoritative; the application pre-check only improves the common duplicate response, and SQL unique violations cover concurrent requests.
- Registration requires a 12-128 character password and confirmation. No character-composition rule is imposed. The infrastructure adapter uses the versioned ASP.NET Core Identity password-hash format.
- A successful registration returns 201 with user ID, email, and creation time only. It does not issue tokens or send email because JWT signing configuration is empty and there is no email verification lifecycle/provider yet.
- A duplicate email returns 409. This gives the caller a clear conflict response and can reveal that an address is registered; changing to a generic response would require an explicit product policy.
- The migration is added but not applied to the configured database as part of this code change.
