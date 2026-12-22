# Review update decisions

- Only the review owner may update a review; a missing review and a review owned by someone else both return not found.
- Updates replace rating and comment only. Product, qualifying order, author, and creation timestamp remain immutable. Any author edit resets moderation to Pending and clears the previous decision so edited content is reviewed again.
- Clients send the current review `Version`; stale versions return a conflict. EF also checks the version in the update predicate to catch concurrent writes after the initial read.
- Successful updates return the new version so the client can safely submit a later edit.
