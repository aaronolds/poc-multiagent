# Implementation stories

These stories decompose the [final implementation plan](../multi-agent-orchestrator-final-plan.md#12-implementation-milestones-and-exit-gates) and [PRD](../multi-agent-orchestrator-prd.md). Implementation authorization and approved defaults are recorded in Phase 0 of the [progress tracker](PROGRESS.md).

Track story completion and milestone exit gates in the [progress tracker](PROGRESS.md).

Complete and demonstrate each phase's exit gate before starting the next. Phases 1-6 use deterministic fake model clients and require no deployed endpoint or Azure login. Complete application code, infrastructure templates, offline tests, and live evaluation/demonstration instructions before Phase 7 deployment. Offline results verify application mechanics, not live model quality or routing accuracy; all live acceptance requirements remain mandatory in Phase 7.

Story dependencies identify additional sequencing within a phase; phase order is an overarching prerequisite. Deferred stories retain their original IDs for traceability, but S01-02, S01-03, and S06-04 now execute in Phase 7.

| Phase | Stories | Exit gate |
|---|---|---|
| 0. Approve plan | [S00-01](phase-0-approval/S00-01-approve-plan.md) | Stakeholders approve the plan, scope, and defaults and authorize implementation; no application code beforehand. |
| 1. Foundation | [S01-01](phase-1-foundation/S01-01-create-host.md), [S01-04](phase-1-foundation/S01-04-offline-model-verification.md) | Host/configuration and direct requests are verified offline; Bicep templates validate without deployment. |
| 2. Specialists | [S02-01](phase-2-specialists/S02-01-register-specialists.md) | Offline representative requests verify each specialist's instructions and prompt forwarding. |
| 3. Orchestrator | [S03-01](phase-3-orchestrator/S03-01-execution-contract.md), [S03-02](phase-3-orchestrator/S03-02-route-requests.md), [S03-03](phase-3-orchestrator/S03-03-dispatch-results.md) | Offline tests dispatch exactly one registered specialist for scripted valid routes; invalid routes fail closed. |
| 4. Interactive context | [S04-01](phase-4-interactive-context/S04-01-session-history.md), [S04-02](phase-4-interactive-context/S04-02-console-conversation.md) | Offline Architecture -> CSharp -> Architecture flow verifies context forwarding and session isolation. |
| 5. Scheduled prompts | [S05-01](phase-5-scheduling/S05-01-configure-jobs.md), [S05-02](phase-5-scheduling/S05-02-execute-jobs.md), [S05-03](phase-5-scheduling/S05-03-prevent-overlap.md), [S05-04](phase-5-scheduling/S05-04-persist-outcomes.md) | An offline interval executes and saves a result; isolation and overlap behavior are verified. |
| 6. Diagnostics and offline evaluation | [S06-01](phase-6-validation/S06-01-observability.md), [S06-02](phase-6-validation/S06-02-routing-evaluation.md), [S06-03](phase-6-validation/S06-03-failure-tests.md) | Application code and templates are complete; offline tests pass and live evaluation/demonstration commands are ready. |
| 7. Deployment and live acceptance | [S01-02](phase-7-deployment/S01-02-provision-model-infrastructure.md), [S01-03](phase-7-deployment/S01-03-connect-model.md), [S06-04](phase-7-deployment/S06-04-reproduce-demo.md) | Current costs and preview approved; deployment, developer access, direct live request, live routing target, and all POC acceptance gates pass. |

Phase 6 evidence includes the dataset of at least 30 labeled routing cases, an offline-tested evaluation runner, independent invariant tests, comparable diagnostics for both entry points, and prepared live demonstration commands. Phase 7 evidence must include at least 90% correct routing with the configured live model, the three-domain and scheduled demonstration, and verified infrastructure/access. Fake scores do not count toward the live routing target. Token counts are recorded only when the provider supplies them. The POC excludes agent tool access, generated-code execution, durable scheduling, and autonomous task discovery.
