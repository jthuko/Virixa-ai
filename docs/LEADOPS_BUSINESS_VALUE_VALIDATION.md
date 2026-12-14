# LeadOps local business value validation

This test used synthetic inquiries and two isolated benchmark tenants in VirixaAI_Validation. Run it from the repository root with `./scripts/Test-LeadOpsLoad.ps1` after starting the UAT application. The benchmark bypasses neither paid admission nor tenant authorization.

## Measured results after the contention fix

| Simultaneous submissions | Accepted | HTTP 503 | Completed | Failed | Peak observed queue | Mean queue wait | Mean processing duration | Completions/s |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 10 | 10 | 0 | 10 | 0 | 9 | 9,272 ms | 923 ms | 0.43 |
| 50 | 50 | 0 | 50 | 0 | 43 | 34,077 ms | 1,138 ms | 0.58 |
| 100 | 52 | 48 | 52 | 0 | 42 | 37,236 ms | 928 ms | 0.59 |

The tenants completed 5 and 5, 25 and 25, and 27 and 25 executions at the three load levels. Both tenants denied direct reads from the other tenant. API process CPU increased by 67.67 seconds over the run. Peak working set since process startup was 201.7 MiB. Queue depth was sampled. Queue wait and execution duration use persisted timestamps.

The run created 112 unique leads, applied 112 workflow charges and assigned 112 leads to the expected account. Six replay submissions returned the original execution. It observed zero duplicate executions, zero duplicate charges, zero AI invocations, zero simulated AI cost, and zero manual reviews or approval outcomes in this deterministic-only cohort. All 112 completed inquiries were processed without AI.

The separate three-case simulator run exercised one deterministic inquiry, one ambiguous inquiry with an allowed simulator call, and one ambiguous inquiry denied AI allowance. The allowed case consumed 177 simulated credits at a simulated cost of USD 0.00177. The denied case consumed zero AI credits. Approval outcomes were exercised separately in the live regression, including approval, rejection, cancellation and expiration. The n8n demonstration also completed after human approval.

The first load run exposed SQL contention and HTTP 500 responses. That run accepted 4, 5 and 3 requests at the three load levels. After the isolation and admission fixes, the remaining high-volume rejections were bounded HTTP 503 backpressure. These local measurements do not establish production capacity or customer savings.
