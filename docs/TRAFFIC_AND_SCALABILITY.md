# Traffic and scalability

The approval outbox worker polls SQL Server once per second. LeadOps__WorkerConcurrency bounds the number of tenants selected in one process and each poll selects at most one ready item per tenant. A SQL application lock serializes the database work for that organization across API processes.

Signed intake retains the existing source rate limiter and the transactional tenant and platform allowances. Configurable per-tenant intake rate limits, global concurrency across replicas, queue admission backpressure, queue telemetry and the 10/50/100 request load test are pending. This implementation has no measured throughput or production capacity figures.

## SQL queue controls

| Configuration | Default |
| --- | ---: |
| LeadOps__WorkerConcurrency | 2 per API process |
| LeadOps__GlobalWorkerConcurrency | 16 |
| LeadOps__OrganizationWorkerConcurrency | 1 |
| LeadOps__WorkerLeaseSeconds | 40 |
| LeadOps__OrganizationIntakePerMinute | 120 |
| LeadOps__GlobalIntakeQueueCapacity | 2,000 |
| LeadOps__OrganizationIntakeQueueCapacity | 250 |

Per-organization admission is serialized in SQL. Saturated admission returns 429 for the intake rate or 503 for queue capacity, with Retry-After. The signed route also retains its independent IP rate limit. SQL holds and queues are admitted in one transaction. Claims are oldest due first, selecting at most one item per organization per poll. Delay on worker scan errors increases exponentially up to 60 seconds. Job retries have their own attempt and delay limits. The Virixa.LeadOps.Queue meter records virixa.leadops.queue.depth and virixa.leadops.queue.wait in seconds. Sampled queue depths and wait times are reported separately by the local benchmark.

The API also limits concurrent HTTP intake per process with LeadOps__ConcurrentIntakeRequests (default 6) and LeadOps__IntakeRequestQueueCapacity (default 128). SQL reads for work protected by application locks use READ COMMITTED. Temporary lock errors retry with the original idempotency key and then return 503 with Retry-After. See [the measured 10/50/100 results](LEADOPS_BUSINESS_VALUE_VALIDATION.md).

## Phase 7 retry verification

Use the original submission identity and body when retrying 503. Clients honor bounded Retry-After guidance and use jitter when retrying. Bursts and recovery are measured separately in the load harness. A controlled rejection does not represent a durably accepted execution. [Operational recovery](OPERATIONAL_RECOVERY.md).
