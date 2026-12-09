# Traffic and scalability

The approval outbox worker polls SQL Server once per second. LeadOps__WorkerConcurrency bounds the number of tenants selected in one process and each poll selects at most one ready item per tenant. A SQL application lock serializes the database work for that organization across API processes.

Signed intake retains the existing source rate limiter and the transactional tenant and platform allowances. Configurable per-tenant intake rate limits, global concurrency across replicas, queue admission backpressure, queue telemetry and the 10/50/100 request load test are pending. This implementation has no measured throughput or production capacity figures.
