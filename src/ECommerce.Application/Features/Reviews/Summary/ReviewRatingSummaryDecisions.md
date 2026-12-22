# Review rating summary decisions

- Public rating summaries include only `Approved` reviews. Pending and rejected reviews never affect the count or average.
- The summary is calculated from the review rows at read time rather than maintained as mutable product counters. Approval, rejection, and an author edit that returns a review to Pending therefore affect the next summary immediately without a counter-repair job.
- A product with no approved reviews returns `ReviewCount = 0` and a null average, avoiding an implied zero-star rating.
- The aggregate is one grouped database query, supported by an index on product, moderation status, and rating. No trigger or cached summary columns are required.
