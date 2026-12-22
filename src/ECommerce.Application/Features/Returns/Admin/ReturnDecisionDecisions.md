# Return decision decisions

- Only administrators can approve or reject a return request. Decisions apply only while the request is Pending and require the current concurrency version.
- Rejection requires a reason; approval may include an optional note. The actor, decision time, and note are stored on the request.
- A rejected request frees its item quantities for a later request. Approval restores the approved quantities and writes return-specific inventory audit rows in the same transaction as the decision; it does not issue a refund.
- Decision fields have database constraints so non-pending states cannot be persisted without an admin and decision timestamp, and rejected requests cannot omit the reason.
