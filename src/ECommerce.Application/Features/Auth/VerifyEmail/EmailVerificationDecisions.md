# Email verification implementation notes

Registration now creates a 32-byte random verification token, stores only its SHA-256 fingerprint, and sends the raw token through the configured SMTP adapter. Tokens expire after 24 hours and can be consumed once. Login returns 403 until `EmailVerifiedAtUtc` is set. Configure SMTP through the `Email` settings; SMTP credentials must come from secret storage. A verification email is intentionally not logged.
