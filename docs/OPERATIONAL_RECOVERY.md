# Operational recovery

For worker interruption, inspect the execution state and wait for an expired SQL lease to become claimable. Record the original execution ID and use it for reconciliation.

A private dispatch can be queued, processing, waiting for a callback, uncertain or terminal. If an external outcome is uncertain, preserve the execution and wait for independently confirmed completion. An authenticated late callback can settle the scoped execution under its original correlation ID. Duplicate event receipts are acknowledged without a second completion. A pending private dispatch can be cancelled before it starts. A cancellation of local queued work is not confirmation that previously submitted external work was reversed.

When intake responds with 503, respect Retry-After and repeat the same operation key and unchanged payload. Use bounded exponential backoff with jitter. Keep the same event ID and body for signed intake and regenerate timestamp and signature on each delayed delivery. An accepted response has a persistent execution or lead receipt. Never invent a receipt on rejection or when the connection drops.

Local destructive fixture reset and test password rotation require a disposable approved target. Use reset preview to inspect the declared scope before requesting approval.
