# LeadOps test scenarios

| Case | Verification |
| --- | --- |
| Authentication, tenant isolation, allowance contention, signatures, rollback, replay and approval restart | Run the combined API regression in verify-auth-and-tenancy.ps1 against an isolated Release build. |
| Approval backoff, retry cancellation, entitlement expiration and revoked approver | Run the API regression with -WorkerReliability. The regression must be the only active worker against its SQL fixture catalog. |
| Persistent six-tenant UAT and paid admission | Run scripts/Test-LeadOpsEnvironment.ps1 against the started UAT stack. |
| Manual, webhook and website asynchronous admission and same-key replay | Run scripts/Test-LeadOpsQueuedIntake.ps1. It creates three Summit leads and verifies exactly three workflow charges with no AI credit consumption. |
| Relational integrity and SQL accounting | Run verify-relational-integrity.sql and the UsageAccounting.SqlServer project against VirixaAI_Validation. |
| Authenticated visual smoke | Run scripts/Test-LeadOpsBrowser.ps1 with the UAT stack running and Chrome installed. |

