# Implementation stories

These stories decompose the [final implementation plan](../multi-agent-orchestrator-final-plan.md#12-implementation-milestones-and-exit-gates) and [PRD](../multi-agent-orchestrator-prd.md). Implementation authorization and approved defaults are recorded in Phase 0 of the [progress tracker](PROGRESS.md).

Track story completion and milestone exit gates in the [progress tracker](PROGRESS.md).

Complete and demonstrate each phase's exit gate before starting the next. Story dependencies below identify additional sequencing within a phase; phase order is an overarching prerequisite.

| Phase | Stories | Exit gate |
|---|---|---|
| 0. Approve plan | [S00-01](phase-0-approval/S00-01-approve-plan.md) | Stakeholders approve the plan, scope, and defaults and authorize implementation; no application code beforehand. |
| 1. Foundation | [S01-01](phase-1-foundation/S01-01-create-host.md), [S01-02](phase-1-foundation/S01-02-provision-model-infrastructure.md), [S01-03](phase-1-foundation/S01-03-connect-model.md) | Azure model resources and developer access are provisioned; one direct model request works locally without committed secrets. |
| 2. Specialists | [S02-01](phase-2-specialists/S02-01-register-specialists.md) | Each of the three specialists handles a direct representative request. |
| 3. Orchestrator | [S03-01](phase-3-orchestrator/S03-01-execution-contract.md), [S03-02](phase-3-orchestrator/S03-02-route-requests.md), [S03-03](phase-3-orchestrator/S03-03-dispatch-results.md) | User prompts route to exactly one appropriate registered specialist; invalid routes fail closed. |
| 4. Interactive context | [S04-01](phase-4-interactive-context/S04-01-session-history.md), [S04-02](phase-4-interactive-context/S04-02-console-conversation.md) | Architecture → CSharp → Architecture follow-up works with relevant context. |
| 5. Scheduled prompts | [S05-01](phase-5-scheduling/S05-01-configure-jobs.md), [S05-02](phase-5-scheduling/S05-02-execute-jobs.md), [S05-03](phase-5-scheduling/S05-03-prevent-overlap.md), [S05-04](phase-5-scheduling/S05-04-persist-outcomes.md) | A configured interval executes and saves a result; isolation and overlap behavior are verified. |
| 6. Diagnostics and evaluation | [S06-01](phase-6-validation/S06-01-observability.md), [S06-02](phase-6-validation/S06-02-routing-evaluation.md), [S06-03](phase-6-validation/S06-03-failure-tests.md), [S06-04](phase-6-validation/S06-04-reproduce-demo.md) | P0 requirements, acceptance criteria, and failure tests pass; the demonstration is reproducible. |

Phase 6 evidence must include at least 30 labeled routing cases with at least 90% correct, independent invariant tests, the three-domain and scheduled demonstration, and comparable diagnostics for both entry points. Token counts are recorded only when the provider supplies them. The POC excludes agent tool access, generated-code execution, durable scheduling, and autonomous task discovery.
