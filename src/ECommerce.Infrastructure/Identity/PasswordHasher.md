# Password hasher decision

Infrastructure uses ASP.NET Core Identity's `PasswordHasher<TUser>` and its versioned salted PBKDF2 format. This keeps the stored hash format versioned and lets the framework verifier recognize hashes that need rehashing. The Application contract currently returns `bool`, so this task treats both a normal success and a success that needs rehash as valid; rehash-on-login can be added when an authentication/login flow consumes the richer verification result.

The Application registration validator owns the 12-128 character password policy. The infrastructure hasher rejects an empty value but does not duplicate that registration policy. No plaintext password or password hash is logged. Hash verification returns false for empty inputs and malformed encodings.
