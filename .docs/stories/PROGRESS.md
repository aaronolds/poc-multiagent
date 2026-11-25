# Milestone progress tracker

Use this document as the checklist for the [implementation stories](README.md). Check a story only when its acceptance criteria are met. Record in-progress work, blockers, and evidence in the notes for its milestone; leave its checkbox unchecked until complete.

Check a milestone's exit gate only after all its stories are complete and the stated criterion has been demonstrated. Record a date and a link or reference to the approval, demonstration, test results, or other evidence. Complete each gate before starting the next phase.

## Phase 0: Approve plan

- [x] [S00-01: Approve the POC plan](phase-0-approval/S00-01-approve-plan.md)
- [x] **Exit gate:** Stakeholders approve the plan, scope, and defaults and authorize implementation; no application code beforehand.

**Notes / evidence / date:** Stakeholder approved the plan and authorized implementation in the Copilot session on 2026-11-16. Scope amendment also approved: Bicep provisioning for Azure OpenAI and Microsoft Foundry, model deployments, existing developer identity/RBAC, local setup/access verification, and public Entra-authenticated endpoints.

## Phase 1: Foundation

- [x] [S01-01: Create the local host and configuration](phase-1-foundation/S01-01-create-host.md)
- [ ] [S01-02: Provision Azure model infrastructure and developer access](phase-1-foundation/S01-02-provision-model-infrastructure.md)
- [ ] [S01-03: Verify a direct model request](phase-1-foundation/S01-03-connect-model.md)
- [ ] **Exit gate:** Selected Azure model resources are provisioned, developer access is verified, and one direct model request works locally without committed secrets.

**Notes / evidence / date:** S01-01 complete: .NET 10 Generic Host, independently configurable router/specialist models, Azure developer identity, pinned packages, and test project are in place. `dotnet test MultiAgentOrchestrator.sln` passed (5 tests, 2026-11-16). S01-02 is in progress: `infra/main.bicep` provisions either or both providers, model deployments, and least-privilege developer inference roles; `infra/README.md` documents selection, preview, deployment, verification, and cleanup. `az bicep build`, `az bicep lint`, and `az bicep build-params` passed (2026-11-16). No Azure resources have been deployed; deployment awaits an explicit subscription, region/model selection, and cost review. S01-03 remains pending a confirmed deployment and authenticated direct request; no live provider call has been made.

2026-11-25 deployment selection (not deployed): Microsoft Foundry, subscription `16b9fce5-c9aa-4a4d-a0e3-acaf885cb5b6`, resource group `rg-poc-multiagent`, region `northcentralus`, account `aif-poc-multiagent-a5f182` (name available), project `poc-multiagent`, model `gpt-4o-mini` `2024-07-18`, `Standard` SKU, capacity 10 (10K TPM). Values are in the git-ignored `infra/parameters.local.bicepparam`. `westcentralus` was rejected because the subscription has no OpenAI GPT models there. `gpt-4o-mini` 2024-07-18 is marked deprecating, with inference retirement on 2027-04-14. Standard quota is 200K TPM with none used. Retail regional pricing is $0.165 per 1M input and $0.66 per 1M output tokens, with no hourly charge for the account or deployment. Estimated cost is about $0.0012 per routed request and under $5 per month for POC use; the theoretical maximum at the 10K TPM cap is about $9.50 per day. Stakeholder decision: defer deployment until the application code is ready. Azure write operations also require an MFA re-login (`az login --tenant 9d318fa0-2edf-4993-81f4-59f4e6398ceb`) before `what-if` or deployment can run. .NET SDK 10.0.404 tests passed again (5 tests, 2026-11-25).

## Phase 2: Specialists

- [ ] [S02-01: Define and exercise the three specialists](phase-2-specialists/S02-01-register-specialists.md)
- [ ] **Exit gate:** Each of the three specialists handles a direct representative request.

**Notes / evidence / date:** —

## Phase 3: Orchestrator

- [ ] [S03-01: Define shared execution contracts](phase-3-orchestrator/S03-01-execution-contract.md)
- [ ] [S03-02: Route and validate intent](phase-3-orchestrator/S03-02-route-requests.md)
- [ ] [S03-03: Dispatch one specialist and normalize outcomes](phase-3-orchestrator/S03-03-dispatch-results.md)
- [ ] **Exit gate:** User prompts route to exactly one appropriate registered specialist; invalid routes fail closed.

**Notes / evidence / date:** —

## Phase 4: Interactive context

- [ ] [S04-01: Preserve isolated interactive session history](phase-4-interactive-context/S04-01-session-history.md)
- [ ] [S04-02: Run an interactive conversation](phase-4-interactive-context/S04-02-console-conversation.md)
- [ ] **Exit gate:** An Architecture → CSharp → Architecture follow-up works with relevant context.

**Notes / evidence / date:** —

## Phase 5: Scheduled prompts

- [ ] [S05-01: Configure recurring predefined jobs](phase-5-scheduling/S05-01-configure-jobs.md)
- [ ] [S05-02: Execute scheduled prompts through the orchestrator](phase-5-scheduling/S05-02-execute-jobs.md)
- [ ] [S05-03: Skip overlapping occurrences](phase-5-scheduling/S05-03-prevent-overlap.md)
- [ ] [S05-04: Persist scheduled outcomes locally](phase-5-scheduling/S05-04-persist-outcomes.md)
- [ ] **Exit gate:** A configured interval executes and saves a result; isolation and overlap behavior are verified.

**Notes / evidence / date:** —

## Phase 6: Diagnostics and evaluation

- [ ] [S06-01: Correlate logs and traces](phase-6-validation/S06-01-observability.md)
- [ ] [S06-02: Evaluate routing accuracy](phase-6-validation/S06-02-routing-evaluation.md)
- [ ] [S06-03: Verify failure and lifecycle safeguards](phase-6-validation/S06-03-failure-tests.md)
- [ ] [S06-04: Demonstrate POC exit gates](phase-6-validation/S06-04-reproduce-demo.md)
- [ ] **Exit gate:** P0 requirements, acceptance criteria, and failure tests pass; the demonstration is reproducible.

Evidence includes at least 30 labeled routing cases with at least 90% correct, independent invariant tests, the three-domain and scheduled demonstration, and comparable diagnostics for both entry points.

**Notes / evidence / date:** —
