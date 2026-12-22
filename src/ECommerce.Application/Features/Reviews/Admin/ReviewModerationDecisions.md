# Review moderation decisions

- New reviews start as `Pending`; admins may approve or reject them. A moderation note is optional and limited to 500 characters.
- Moderation stores the admin ID, decision time, note, and current status on the review. The admin listing can filter by status and returns at most 200 records per call.
- Admins may change an existing decision when needed. Every decision requires the current version so stale concurrent changes return a conflict.
- If the author edits a review, its status returns to Pending and the prior current-decision fields are cleared; edited content needs fresh approval.
