# Email verification decision (Task 034)

Email verification is not selected in this iteration. The application has an email-sender contract but no configured delivery provider, verification-token persistence, expiry/replay rules, or account confirmation field. Registration and login therefore remain immediate. Adding a half-configured flow would strand users and claim an unverified account state; revisit after delivery and token lifecycle rules are approved.
