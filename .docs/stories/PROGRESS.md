# Milestone progress tracker

Use this document as the checklist for the [implementation stories](README.md). Check a story only when its acceptance criteria are met. Record in-progress work, blockers, and evidence in the notes for its milestone; leave its checkbox unchecked until complete.

Check a milestone's exit gate only after all its stories are complete and the stated criterion has been demonstrated. Record a date and a link or reference to the approval, demonstration, test results, or other evidence. Complete each gate before starting the next phase.

**Approved sequencing amendment (2026-11-25):** The stakeholder directed that deployment happen at the end, once the code is done. Phases 1-6 now require only offline implementation evidence using deterministic fake model clients, plus infrastructure-template validation. Complete application code, offline tests, and live evaluation/demonstration instructions before Phase 7 deployment. S01-02, S01-03, and S06-04 retain their IDs but move to Phase 7. Live authentication, model quality, routing accuracy, and end-to-end acceptance remain required there; fake results do not satisfy them.

## Phase 0: Approve plan

- [x] [S00-01: Approve the POC plan](phase-0-approval/S00-01-approve-plan.md)
- [x] **Exit gate:** Stakeholders approve the plan, scope, and defaults and authorize implementation; no application code beforehand.

**Notes / evidence / date:** Stakeholder approved the plan and authorized implementation in the Copilot session on 2026-11-16. Scope amendment also approved: Bicep provisioning for Azure OpenAI and Microsoft Foundry, model deployments, existing developer identity/RBAC, local setup/access verification, and public Entra-authenticated endpoints.

## Phase 1: Foundation

- [x] [S01-01: Create the local host and configuration](phase-1-foundation/S01-01-create-host.md)
- [x] [S01-04: Implement and verify model requests offline](phase-1-foundation/S01-04-offline-model-verification.md)
- [x] **Exit gate:** Host/configuration and direct requests are verified offline; Bicep templates validate without deployment.

**Notes / evidence / date:** Phase 1 exit gate demonstrated offline on 2026-11-25. S01-01 provides the .NET 10 Generic Host, independently configurable router/specialist models, Azure developer identity, pinned packages, and test project. S01-04 adds the replaceable `IModelAgentFactory` boundary and test-only scripted chat clients that exercise `DirectModelRequest` with real Agent Framework agents and no network or Azure credentials. Tests verify both provider configurations reaching the boundary, instructions/context and prompt forwarding, output limits, successful/scripted responses, invalid settings rejected before agent creation, bounded transient retries, non-transient/authentication failures without retries, per-attempt timeouts even for a client that ignores cancellation, caller cancellation, and sanitized console messages. Production Azure OpenAI and Foundry construction remains unchanged; live SDK/service compatibility is not established by these fakes.

`dotnet test MultiAgentOrchestrator.slnx --no-restore --filter 'FullyQualifiedName~DirectModelRequestTests|FullyQualifiedName~ModelOptionsValidatorTests'` passed all 24 foundation tests (5 configuration and 19 model scenarios) with .NET SDK 10.0.404 on 2026-11-25. `dotnet format MultiAgentOrchestrator.slnx --verify-no-changes --no-restore --include <changed C# files>` passed. Both commands were rechecked after migrating the solution to SLNX on 2026-11-25, preserving its projects, folders, and configuration mappings. `az bicep build --file infra/main.bicep --stdout`, `az bicep lint --file infra/main.bicep`, and `az bicep build-params --file infra/parameters.example.bicepparam --stdout` passed again without deployment on 2026-11-25 (Bicep 0.39.26; only an available-upgrade notice). `infra/README.md` documents provider selection, preview, deployment, verification, and cleanup. Deployment, live authentication, answer quality, and routing accuracy remain deliberately deferred to Phase 7.

## Phase 2: Specialists

- [x] [S02-01: Define and exercise the three specialists](phase-2-specialists/S02-01-register-specialists.md)
- [x] **Exit gate:** Offline representative requests verify each specialist's instructions and prompt forwarding.

**Notes / evidence / date:** Phase 2 exit gate demonstrated offline on 2026-11-25. `SpecialistRegistry` uses a frozen, case-sensitive allowlist containing exactly `General`, `Architecture`, and `CSharp`. Each agent receives distinct domain instructions, the shared orchestrator-only dispatch policy, and the configured specialist model; no external or inter-agent tools are supplied. `IModelAgentFactory` now accepts explicit instructions and agent names for both Azure OpenAI and Foundry while preserving the direct-request behavior. The host registers the registry for Phase 3 orchestration; the console intentionally remains a direct-model request at this milestone.

`dotnet test MultiAgentOrchestrator.slnx --no-restore --filter 'FullyQualifiedName~SpecialistRegistryTests|FullyQualifiedName~DirectModelRequestTests|FullyQualifiedName~ModelOptionsValidatorTests'` passed all 32 tests (8 specialist scenarios plus 24 foundation scenarios) with .NET SDK 10.0.404 on 2026-11-25. The representative general, architecture, and C# prompts return their scripted responses with distinct instructions and unchanged prompts for both provider configurations. Adversarial prompts remain user messages, do not replace configured instructions, and receive no tools; unknown, differently cased, and empty agent IDs fail lookup without model invocation. `dotnet format MultiAgentOrchestrator.slnx --verify-no-changes --no-restore --include <changed C# files>` passed. These checks establish application boundaries, not live model compliance, appropriately scoped answer quality, or provider SDK/service compatibility; live acceptance remains in Phase 7.

## Phase 3: Orchestrator

- [x] [S03-01: Define shared execution contracts](phase-3-orchestrator/S03-01-execution-contract.md)
- [x] [S03-02: Route and validate intent](phase-3-orchestrator/S03-02-route-requests.md)
- [x] [S03-03: Dispatch one specialist and normalize outcomes](phase-3-orchestrator/S03-03-dispatch-results.md)
- [x] **Exit gate:** Offline tests dispatch exactly one registered specialist for scripted valid routes; invalid routes fail closed.

**Notes / evidence / date:** Phase 3 exit gate demonstrated offline on 2026-11-25. Shared request/result contracts carry correlation and source/session/job identifiers, submission/start/completion timestamps, monotonic elapsed time, cancellation, optional model/token usage, sanitized errors, and all five planned statuses. `IntentRouter` supplies a constrained JSON schema and domain/mixed-intent/context instructions. It validates required properties/types, rejects extra or duplicate fields, checks clarification/target consistency, and enforces the case-sensitive registry allowlist. Malformed output receives at most one retry; unknown or inconsistent targets fail immediately without fallback or specialist invocation. Clarification never invokes a specialist or waits for a scheduled user.

`ExecutionOrchestrator` forwards supplied user/assistant context and the unchanged prompt to both stages, dispatches exactly one selected specialist, and normalizes failure/cancellation outcomes. Inherited scheduled context and system/tool-role context are rejected at the request boundary. The shared `AgentModelRequest` preserves direct-request timeouts and transient retry budgets. Router/direct retries are bounded; routed specialists are deliberately not replayed, regardless of their configured retry budget, to maintain single dispatch. Azure OpenAI and Foundry SDK retry policies are explicitly disabled; Foundry still uses the project's Responses API, now constructed explicitly to control that policy. The evaluation API adapter and service compatibility remain subject to Phase 7 live verification.

`dotnet test MultiAgentOrchestrator.slnx --no-restore --filter 'FullyQualifiedName~ExecutionOrchestratorTests|FullyQualifiedName~DirectModelRequestTests|FullyQualifiedName~SpecialistRegistryTests|FullyQualifiedName~ModelOptionsValidatorTests'` passed all 69 tests (37 orchestration scenarios plus the 32 prior scenarios) with .NET SDK 10.0.404 on 2026-11-25. Evidence covers all three valid targets; source/session/job correlation; prompt/context/limit forwarding; schema/allowlist failures; malformed and transient retry bounds; interactive/scheduled clarification; provider, authentication, configuration, timeout, and unexpected failures; cancellation at either stage; no specialist replay; and supplied-only usage, including partial usage across a failed routing retry. `dotnet format MultiAgentOrchestrator.slnx --verify-no-changes --no-restore --include <changed C# files>` passed.

The console now submits one routed interactive request by default; `--direct` preserves standalone provider verification. Offline console checks confirmed missing router settings and invalid direct settings exit with configuration errors without model calls. Session-history storage, conversation looping/reset, and actual scheduling are not implemented here. Offline scores do not establish classification accuracy or answer quality. Phase 4 interactive context is next; no Azure resources were deployed.

## Phase 4: Interactive context

- [x] [S04-01: Preserve isolated interactive session history](phase-4-interactive-context/S04-01-session-history.md)
- [x] [S04-02: Run an interactive conversation](phase-4-interactive-context/S04-02-console-conversation.md)
- [x] **Exit gate:** Offline Architecture -> CSharp -> Architecture flow verifies context forwarding and session isolation.

**Notes / evidence / date:** Phase 4 exit gate demonstrated offline on 2026-11-30. `SessionHistory` retains user/assistant exchanges in memory by session ID and returns independent snapshots. `ExecutionOrchestrator` retrieves prior interactive turns before every routing decision and supplies the same conversation to the selected specialist. Completed exchanges and clarification questions are retained so clarification can be answered on the next turn; failed and canceled exchanges are excluded. Separate sessions and new history-store instances have no inherited turns. Scheduled requests bypass the history store for both reads and writes, even when supplied an existing interactive session ID.

`ConversationConsole` replaces single-turn routed input with a conversation loop while preserving the original prompt text and creating a distinct request ID per turn. `/reset` removes the current history and starts a new session; `/exit`, EOF, and Ctrl+C terminate the conversation and release its history. Recoverable failures and clarification leave the loop open; invalid model configuration stops with exit code 2. Cancellation interrupts blocked console input as well as model execution. `--direct` remains a standalone, single-turn verification path without a router requirement.

`dotnet test MultiAgentOrchestrator.slnx --no-restore --verbosity minimal` passed all 85 tests (16 new Phase 4 scenarios plus the 69 prior scenarios). New evidence covers Architecture -> CSharp -> Architecture with another session interleaved, exact user/assistant context at both model stages, reset/restart isolation, scheduled-history isolation, clarification follow-ups, failed/canceled history exclusion, independent snapshots, and conversation lifecycle behavior. An additional scripted console scenario exercises the real orchestrator and Agent Framework agents across all three turns. `dotnet format MultiAgentOrchestrator.slnx --verify-no-changes --no-restore --include <changed C# files>` passed.

Offline host smoke checks used dummy Azure OpenAI settings without model calls to verify blank input, reset/exit, EOF, and SIGINT while blocked on console input. A separate `--direct` check verified single-turn validation without router settings. No Azure resources were deployed and no live model call was made. History is untruncated and memory-only; model context limits and live answer quality remain provider-dependent. Phase 5 scheduled prompts is next.

## Phase 5: Scheduled prompts

- [x] [S05-01: Configure recurring predefined jobs](phase-5-scheduling/S05-01-configure-jobs.md)
- [x] [S05-02: Execute scheduled prompts through the orchestrator](phase-5-scheduling/S05-02-execute-jobs.md)
- [x] [S05-03: Skip overlapping occurrences](phase-5-scheduling/S05-03-prevent-overlap.md)
- [x] [S05-04: Persist scheduled outcomes locally](phase-5-scheduling/S05-04-persist-outcomes.md)
- [x] **Exit gate:** An offline interval executes and saves a result; isolation and overlap behavior are verified.

**Notes / evidence / date:** Phase 5 exit gate demonstrated offline on 2026-12-01. `Scheduling:Jobs` supports enabled/disabled predefined prompts, fractional-minute intervals, and optional startup execution (false by default). Strict startup binding and validation reject unsupported fields, malformed value types, unsafe or case-insensitively conflicting job IDs, empty prompts, and unsupported timer intervals without exposing configuration values. Configuration is read at startup; changes require a restart.

`ScheduledPromptWorker` is an in-process `BackgroundService` using independent per-job periodic timers and the shared `IExecutionOrchestrator`. Each occurrence forwards the exact configured prompt with `Source=Scheduled`, its job ID, a distinct request ID, a fresh session ID, and host cancellation. There is no cron/calendar scheduling, durable schedule state, generated work, or missed-run catch-up. A job remains active through execution and persistence; its overlapping triggers produce distinct `Skipped` outcomes without another orchestrator call, while unrelated jobs continue. Completion, failure, and cancellation release the active-run guard.

`ScheduledResultStore` atomically publishes one JSON file per job/request under the host content root's Git-ignored `output/scheduled/`, without overwriting existing records. It preserves complete answers or controlled diagnostics, all five statuses, timestamps, routing/agent metadata, and supplied model usage. Temporary writes are cleaned up when feasible. Shutdown cancels active model requests but permits a separate best-effort save bounded to five seconds per write. Unexpected execution and persistence failures have sanitized diagnostics; a failed write never produces a saved-file notification. Scheduled telemetry contains metadata only, not full prompts or answers.

The normal console now starts and stops the Generic Host and scheduler together; exit, EOF, Ctrl+C, and host shutdown stop scheduled work. `--scheduled-only` supports unattended operation without reading stdin and requires an enabled job. `--direct` remains a standalone path without scheduling and cannot be combined with scheduler-only mode. The README documents configuration, short demonstration intervals, output inspection, restart/overlap semantics, and local data handling.

`dotnet test MultiAgentOrchestrator.slnx --no-restore --verbosity minimal` passed all 125 tests (40 new Phase 5 scenarios plus the 85 prior scenarios) with .NET SDK 10.0.115. The hosted interval test in `tests/Orchestrator.Tests/Scheduling/ScheduledPromptWorkerTests.cs` binds a configured 60 ms interval, executes the real orchestrator and Agent Framework agents with scripted clients, and reads completed and clarification-required JSON records from disk. It verifies exact prompt forwarding, fresh sessions, supplied token usage, no interactive/prior-scheduled history, and no clarification specialist call. Deterministic-clock scenarios verify optional startup runs, disabled jobs, no restart catch-up, per-job overlap skips, unrelated-job progress, and guard release after completion/failure/cancellation. Additional cases exercise all persisted statuses, cancellation and bounded shutdown persistence, unsafe identifiers, no overwrites, invalid configuration, execution failure, and sanitized save failures. Ten repeated runs of the interval/overlap scenarios passed after eliminating a test-only race between observing a saved record and the occurrence task releasing its guard.

`dotnet format MultiAgentOrchestrator.slnx --verify-no-changes --no-restore --include <changed C# files>` passed. Executable smoke checks with dummy settings and no model calls verified reset/exit, direct-mode input validation, conflicting flags, scheduler-only enabled-job validation, sanitized malformed configuration, and graceful SIGTERM shutdown of both blocked console input and scheduler-only mode. `git check-ignore` confirmed scheduled output is excluded at both repository and project content roots. No Azure resources were deployed and no live model call was made; model quality and service compatibility remain Phase 7 checks. Phase 6 diagnostics and offline evaluation is next.

## Phase 6: Diagnostics and offline evaluation

- [ ] [S06-01: Correlate logs and traces](phase-6-validation/S06-01-observability.md)
- [ ] [S06-02: Prepare the routing evaluation](phase-6-validation/S06-02-routing-evaluation.md)
- [ ] [S06-03: Verify failure and lifecycle safeguards](phase-6-validation/S06-03-failure-tests.md)
- [ ] **Exit gate:** Application code and infrastructure templates are complete; offline tests pass and live evaluation/demonstration commands are ready.

Evidence includes a dataset of at least 30 labeled routing cases, an offline-tested evaluation runner, independent invariant tests, comparable diagnostics for both entry points, and prepared live demonstration instructions. Fake scores verify the runner only; they do not establish routing accuracy.

**Notes / evidence / date:** —

## Phase 7: Deployment and live acceptance

- [ ] [S01-02: Provision Azure model infrastructure and developer access](phase-7-deployment/S01-02-provision-model-infrastructure.md)
- [ ] [S01-03: Verify a direct model request](phase-7-deployment/S01-03-connect-model.md)
- [ ] [S06-04: Demonstrate POC exit gates](phase-7-deployment/S06-04-reproduce-demo.md)
- [ ] **Exit gate:** Current costs and deployment preview are approved; Azure resources and developer access are verified; a direct live request, live routing target, and all POC acceptance gates pass.

Begin deployment only after Phase 6 code readiness. Final evidence includes at least 90% correct routing across at least 30 labeled cases using the configured live model, independent invariant tests, the three-domain and scheduled demonstration, and comparable diagnostics for both entry points. Recheck model availability, quota, and pricing before deployment approval.

**Notes / evidence / date:** S01-02 templates and deployment documentation are prepared, but no Azure resources have been deployed. S01-03 remains pending a confirmed deployment and authenticated direct request; no live provider call has been made.

2026-11-25 deployment selection (not deployed): Microsoft Foundry, subscription `16b9fce5-c9aa-4a4d-a0e3-acaf885cb5b6`, resource group `rg-poc-multiagent`, region `northcentralus`, account `aif-poc-multiagent-a5f182` (name available), project `poc-multiagent`, model `gpt-4o-mini` `2024-07-18`, `Standard` SKU, capacity 10 (10K TPM). Values are in the git-ignored `infra/parameters.local.bicepparam`. `westcentralus` was rejected because the subscription has no OpenAI GPT models there. `gpt-4o-mini` 2024-07-18 is marked deprecating, with inference retirement on 2027-04-14. Standard quota is 200K TPM with none used. Retail regional pricing is $0.165 per 1M input and $0.66 per 1M output tokens, with no hourly charge for the account or deployment. Estimated cost is about $0.0012 per routed request and under $5 per month for POC use; the theoretical maximum at the 10K TPM cap is about $9.50 per day. Stakeholder decision: defer deployment until the application code is ready. Azure write operations also require an MFA re-login (`az login --tenant 9d318fa0-2edf-4993-81f4-59f4e6398ceb`) before `what-if` or deployment can run. These selections and estimates are historical preparation, not deployment approval.
