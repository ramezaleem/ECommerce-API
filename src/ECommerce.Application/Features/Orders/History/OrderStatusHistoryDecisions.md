# Order status history decisions

- A new order starts with one history entry whose source status is null and destination is `PendingPayment`.
- Each valid domain transition appends one entry with a per-order sequence, previous status, next status, and UTC timestamp. Failed transitions append nothing.
- The history is exposed only for the authenticated order owner. Missing and foreign orders share a 404 response to avoid disclosing order existence.
- History entries are treated as append-only; deletion follows order deletion only. Status transitions and history rows are persisted together when the order aggregate is saved.
- The migration seeds one baseline row for orders that already exist when this migration is applied, using their current status and `UpdatedAtUtc`. Earlier transitions cannot be reconstructed because no history was previously stored.
