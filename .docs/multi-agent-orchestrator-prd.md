# Product Requirements Document
## Multi-Agent Orchestrator Proof of Concept

**Version:** 1.2 | **Date:** November 25, 2026 | **Status:** Approved with infrastructure scope and code-first sequencing amendments

**Related design:** *Multi-Agent Orchestrator POC: Final Implementation Plan*, version 1.2, November 25, 2026

**Implementation authorization:** Approved. Azure model infrastructure provisioning via Bicep is included; the application remains local. Complete code and offline verification before deployment; live verification occurs in final milestone M7.

**Document authority:** This Markdown PRD is the current source of truth. The companion `.docx` is retained as an earlier export, not the current delivery plan.

---

## 1. Product Overview

### 1.1 Summary

Create a local proof of concept (POC) that demonstrates a **centralized AI orchestrator** capable of receiving a task, selecting one of three specialized AI agents, delegating the task, and returning or storing the result. The orchestrator must accept tasks from both an **interactive console** and a **scheduled predefined query**, using the same routing and execution pipeline.

The three agents are:

1. **General Agent:** General questions and explanations.
2. **Software Architecture Agent:** Architecture choices, patterns, tradeoffs, and system design.
3. **C# Coding Agent:** C#/.NET coding, debugging, refactoring, and testing guidance.

This is an evaluation of orchestration behavior, not a production agent platform. V1 delegates a request to **exactly one** specialist. The effort includes Bicep provisioning for Azure OpenAI and Microsoft Foundry model resources/deployments and local developer access. No autonomous discovery of tasks, agent collaboration, external tools, or execution of generated code is required.

### 1.2 Problem Statement

A single conversational model does not demonstrate how a reusable agent architecture can direct different task types to purpose-built agents, preserve relevant interactive context, and execute predefined tasks without user intervention. The POC should validate these behaviors, including repeatable setup of its model infrastructure, before introducing additional agents or enterprise infrastructure.

### 1.3 Product Hypothesis

A simple, centralized orchestrator can route general, architecture, and C# development requests consistently, preserve useful conversational context across specialty changes, and process configured scheduled prompts with the same reliability and visibility as interactive requests.

## 2. Goals and Success Measures

### 2.1 Goals

- **G1.** Prove intent-based routing to the correct specialist for three domains.
- **G2.** Prove that an interactive conversation can switch specialists while retaining relevant context.
- **G3.** Prove unattended, interval-based execution of a predefined prompt using the same orchestrator.
- **G4.** Make each request inspectable through execution outcomes and basic telemetry.
- **G5.** Keep the POC small enough to modify and extend without refactoring a production platform.
- **G6.** Provision the model resources and least-privilege local developer access repeatably with Azure Bicep.

### 2.2 Measurable Success Criteria

| ID | Measure | POC exit target |
|---|---|---|
| KPI-01 | Routing accuracy on a labeled evaluation set | At least 90% across at least 30 prompts, including follow-ups and mixed-intent cases |
| KPI-02 | Single-specialist execution | 100% of successfully routed requests invoke exactly one registered specialist |
| KPI-03 | Interactive context handoff | A demonstrated Architecture → C# Coding → Architecture conversation retains relevant context |
| KPI-04 | Scheduled execution | At least one configured interval-triggered prompt runs unattended and persists its result |
| KPI-05 | Session isolation | Scheduled runs never inherit an interactive conversation's history |
| KPI-06 | Traceability | Every invocation records source, request ID, outcome, selected agent when applicable, and elapsed time |
| KPI-07 | Failure behavior | Invalid routes, provider failures, scheduled clarification, overlap, and cancellation have controlled, observable outcomes |
| KPI-08 | Infrastructure reproducibility | Bicep validation/preview and deployment produce a configured model endpoint and deployment accessible to the authorized developer identity |

**Interpretation:** These targets establish POC feasibility; 90% accuracy on 30 cases is not a production reliability claim. Token usage is reported only when supplied by the model provider.

## 3. Users and Primary Jobs

| User | Job to be done | Success experience |
|---|---|---|
| Interactive evaluator / developer | Ask general, architecture, and C# questions without choosing a specialist | Prompt is routed and answered by the appropriate agent; the selected agent is visible |
| POC operator | Configure and run a recurring prompt without staying at the console | The prompt runs while the host is active; a timestamped result can be inspected |
| Engineering reviewer | Understand why an agent was selected and whether execution succeeded | Inspect request metadata, routing reason, status, duration, and available token usage |

No end-user web interface, role hierarchy, or administration portal is required.

## 4. Key Use Cases and User Stories

| ID | User story | Priority |
|---|---|---|
| US-01 | As an evaluator, I can ask a general question and receive an answer from the General Agent. | P0 |
| US-02 | As an evaluator, I can ask for architecture guidance and receive an Architecture Agent response. | P0 |
| US-03 | As an evaluator, I can ask a C# coding question and receive a Coding Agent response. | P0 |
| US-04 | As an evaluator, I can ask a follow-up that changes specialties without restating relevant context. | P0 |
| US-05 | As an operator, I can configure a recurring prompt that runs without interactive input. | P0 |
| US-06 | As an operator, I can inspect the saved answer and outcome of a scheduled run. | P0 |
| US-07 | As a reviewer, I can compare interactive and scheduled execution metadata. | P0 |
| US-08 | As an evaluator, I receive a clear clarification or failure outcome rather than an arbitrary answer when routing cannot proceed. | P0 |
| US-09 | As an operator, I can disable a configured scheduled prompt without changing orchestration code. | P1 |

**Priority key:** P0 = required for POC exit; P1 = desirable within POC if low cost.

## 5. User Experience and Execution Flows

### 5.1 Interactive Flow

1. The evaluator enters a prompt in a local console session.
2. The orchestrator receives the prompt and relevant prior turns from that interactive session.
3. A router classifies the request as `General`, `Architecture`, or `CSharp`, or identifies the need for clarification.
4. The orchestrator validates the routing decision and invokes **one** registered specialist.
5. The specialist returns an answer; the orchestrator returns the answer, selected agent, and status to the console.
6. The conversation is retained in memory for follow-up requests until the session is reset or the application exits.

**Expected behavior:** Each user turn is routed independently; the selected specialist can change between turns. If the request is ambiguous, the user can clarify interactively.

### 5.2 Scheduled Flow

1. A local scheduler detects that an **enabled, predefined interval-based job** is due while the application is running.
2. The scheduler submits the configured prompt using the **same execution contract and orchestrator** as the console.
3. The run receives a fresh session and cannot read any interactive conversation history.
4. The router selects one specialist, and the orchestrator executes the prompt.
5. The scheduler saves a result record containing the answer, status, agent, request/job IDs, and execution timing.
6. The operator reviews the result in the local output directory.

**Expected behavior:** Scheduled execution never invents new prompts and never asks for interactive clarification. A scheduled request that needs clarification is recorded as `ClarificationRequired` and ends.

### 5.3 Conceptual Product Flow

`Interactive Prompt` OR `Scheduled Predefined Prompt` → `Shared Orchestrator` → `Intent Router` → `One Specialized Agent` → `Answer / Outcome` → `Console Display or Local Scheduled Result`.

## 6. Functional Requirements

### 6.1 Request Intake and Routing

| ID | Requirement | Acceptance evidence |
|---|---|---|
| FR-01 | Accept an interactive prompt from a local console. | Prompt can be submitted and returns a result without directly naming an agent. |
| FR-02 | Accept a scheduled prompt through the same orchestrator interface. | Execution logs show a scheduled source and the normal routing path. |
| FR-03 | Classify each request among the three fixed agents, or return clarification/failure. | Labeled cases produce expected routes; unknown IDs are rejected. |
| FR-04 | Use relevant interactive history for routing and specialist execution. | Follow-up requests correctly reference earlier design context. |
| FR-05 | Validate the router's structured output and restrict dispatch to the registered agents. | Invalid/malformed routes do not invoke a specialist. |
| FR-06 | Invoke at most one specialist for each successfully routed request. | Execution traces show one specialist call per successful request. |
| FR-07 | Provide a controlled clarification outcome when intent is genuinely ambiguous. | Interactive caller receives a clarifying request; scheduled caller persists the outcome. |

### 6.2 Specialist Capabilities and Conversation

| ID | Requirement | Acceptance evidence |
|---|---|---|
| FR-08 | Provide distinct instructions for General, Architecture, and C# Coding agents. | Representative prompts yield appropriately scoped answers. |
| FR-09 | Display the selected agent with interactive responses. | Evaluator can identify which specialist produced each answer. |
| FR-10 | Retain interactive session history in memory; allow an independent new/reset session. | Follow-ups work within a session; reset removes prior context. |
| FR-11 | Prevent scheduled executions from inheriting interactive history. | Scheduled result contains no unrelated interactive context. |

### 6.3 Scheduled Queries

| ID | Requirement | Acceptance evidence |
|---|---|---|
| FR-12 | Define each scheduled job with `JobId`, `Enabled`, `Prompt`, `IntervalMinutes`, and optional `RunOnStartup`. | Operator can configure a valid scheduled job without code edits. |
| FR-13 | Trigger enabled jobs on a recurring interval while the host is running. | A short demonstration interval runs the configured prompt unattended. |
| FR-14 | Prevent concurrent runs of the same job; skip and record overlapping occurrences. | Simulated long-running job does not overlap itself. |
| FR-15 | Do not replay missed runs when the application restarts. | Restart behavior is documented and observable. |
| FR-16 | Save each completed, failed, cancelled, skipped, or clarification-required scheduled outcome locally when feasible. | Each tested scheduled outcome has an inspectable result record. |

### 6.4 Results, Diagnostics, and Errors

| ID | Requirement | Acceptance evidence |
|---|---|---|
| FR-17 | Record a unique request ID, invocation source, selected agent if applicable, outcome, and timestamps. | These fields are present for interactive and scheduled traces. |
| FR-18 | Record routing reason, routing/specialist duration, model IDs, and provider-reported token counts when available. | Diagnostics show each available field without fabricated token values. |
| FR-19 | Handle model timeouts, cancellation, transient errors, and invalid routing without uncontrolled retries. | Failure tests terminate with a bounded, understandable outcome. |
| FR-20 | Keep full prompts and responses out of telemetry by default. | Log inspection finds metadata but no full content by default. |

### 6.5 Azure Model Infrastructure

| ID | Requirement | Acceptance evidence |
|---|---|---|
| INF-01 | Provision Azure OpenAI and/or Microsoft Foundry resources and model deployments with parameterized Bicep. | A reviewed deployment preview creates the selected resource/project and deployment in the chosen region. |
| INF-02 | Grant the existing local developer identity the least-privilege roles required to use the selected model endpoint. | Role assignments target the selected resource/project and the configured principal ID; no credentials are committed. |
| INF-03 | Document Azure CLI/Bicep prerequisites, subscription and region selection, deployment preview, endpoint outputs, access verification, and cleanup. | A developer can follow the setup guide from an Azure login to a verified direct model request. |
| INF-04 | Use public model endpoints with Entra authentication and RBAC for this local POC. | A local request succeeds without API keys; private networking is not required. |

## 7. Business Rules and State Model

- **BR-01:** The orchestrator owns routing and delegation; specialists cannot call each other in V1.
- **BR-02:** A successfully routed request uses one router decision and one specialist invocation, excluding bounded routing retries.
- **BR-03:** Interactive requests can use session history; scheduled requests always use a new, independent session.
- **BR-04:** The schedule is a trigger, not a planning agent. It submits the exact configured prompt.
- **BR-05:** The in-process scheduler runs only while the host is active. Missed triggers are not recovered after restart.
- **BR-06:** When a scheduled occurrence overlaps its own active execution, record `Skipped`; do not launch a duplicate.
- **BR-07:** Unknown agent IDs are invalid. Do not silently substitute another agent.
- **BR-08:** Scheduled requests never wait for a human clarification.

**Supported outcomes:** `Completed`, `ClarificationRequired`, `Failed`, `Cancelled`, `Skipped`.

## 8. Non-Functional Requirements

| ID | Quality attribute | POC requirement |
|---|---|---|
| NFR-01 | Simplicity | One host project and one test project initially; avoid unnecessary service boundaries. |
| NFR-02 | Technology | Use C#/.NET 10 and Microsoft Agent Framework, subject to compatible package versions. |
| NFR-03 | Configuration | Endpoint, deployment/model IDs, scheduling jobs, timeouts, and retry limits are configuration-driven. |
| NFR-04 | Security | No secrets in source control, no arbitrary tool execution, repository edits, or generated-code execution. |
| NFR-05 | Isolation | Separate interactive and scheduled session scopes; no cross-session history leakage. |
| NFR-06 | Observability | Structured logs and OpenTelemetry metadata use a common request correlation ID. |
| NFR-07 | Reliability | Validate routes, bound retries/timeouts, and handle cancellation and scheduled overlaps. |
| NFR-08 | Data handling | Store scheduled results locally in a Git-ignored directory; do not log full prompt/answer content by default. |
| NFR-09 | Model portability | Allow independently configured router and specialist model selections; a shared model is acceptable initially. |
| NFR-10 | Infrastructure as code | Bicep templates are parameterized and repeatable; no credentials or subscription-specific identifiers are committed. |

**Performance note:** No hard latency SLA is imposed for this POC. Execution durations must be measured and reported to inform future sizing.

## 9. Data and Configuration Requirements

### 9.1 Execution Request

Minimum fields: `RequestId`, `Source`, `Prompt`, `SessionId`, optional `JobId`, `RequestedAtUtc`, and cancellation signal.

### 9.2 Routing Decision

Minimum fields: `AgentId` (one of `General`, `Architecture`, `CSharp`, or none for clarification), `Reason`, and `RequiresClarification`.

### 9.3 Execution Result

Minimum fields: `RequestId`, `Source`, `SessionId`, optional `JobId`, `SelectedAgent`, `RoutingReason`, `Status`, `ResponseText`, start/complete timestamps, elapsed milliseconds, available router/specialist model and token usage, and sanitized error information where relevant.

### 9.4 Storage and Retention

Interactive sessions are **in memory only** and may be lost on restart. Scheduled outcomes are persisted as one local machine-readable file per run under `output/scheduled/`, keyed by job/request identifiers. This directory is excluded from version control. No database, cross-machine retention guarantee, or centralized audit store is required.

## 10. Scope Boundaries

### Included in V1

- One centralized orchestrator and three registered specialists.
- Intent-based routing, structured validation, and single-agent dispatch.
- Local interactive console and in-memory multi-turn context.
- In-process recurring schedules using predefined prompts.
- Scheduled result files, diagnostics, and basic automated evaluation.
- Bicep provisioning for Azure OpenAI and Microsoft Foundry model resources/deployments, existing developer identity RBAC, and local setup/access verification.

### Explicitly Excluded

- Autonomous/proactive task discovery (previously discussed Option B).
- Multi-agent chains, collaboration, handoffs, or specialist-to-specialist messaging.
- MCP servers, external data retrieval, shell/repository write access, and generated-code execution.
- Web UI, public API, Teams integration, or Azure hosting for the console application.
- Private endpoints/VNet integration, production landing zones, high availability, and production policy controls.
- Database-backed history, RAG, durable queues, distributed scheduling, cron/calendar schedules, and missed-run recovery.
- Production SLAs, operational dashboards, approvals, or granular enterprise policy controls.

## 11. Acceptance Test Scenarios

| Test | Given / When | Then |
|---|---|---|
| AT-01 | Ask “What is Chesterton's Fence?” | General Agent selected and answer returned. |
| AT-02 | Ask “Design a resilient event-driven service in Azure.” | Architecture Agent selected and design guidance returned. |
| AT-03 | Ask “Write a .NET 10 C# Service Bus consumer.” | C# Coding Agent selected and code guidance returned. |
| AT-04 | Discuss design, ask “Now implement it in C#,” then ask for a tradeoff review. | Agent sequence Architecture → CSharp → Architecture; relevant history survives. |
| AT-05 | Enable a short-interval predefined C# prompt. | Job runs unattended through shared orchestrator and result is saved. |
| AT-06 | Trigger a scheduled job while an interactive session exists. | No interactive history appears in the scheduled run. |
| AT-07 | Return malformed or unknown agent classification. | No specialist invoked; controlled failure recorded. |
| AT-08 | Trigger another occurrence while the same job is still executing. | New occurrence is skipped and recorded. |
| AT-09 | Scheduled prompt requires clarification. | `ClarificationRequired` is persisted, with no interactive wait. |
| AT-10 | Simulate provider timeout, cancellation, and restart. | Bounded failures, clear outcomes, and no missed-run catch-up. |
| AT-11 | Inspect both invocation sources. | Request/source/agent/outcome/timing and available usage data are visible. |

The routing evaluation set must include **at least 30 labeled cases** across the three domains, follow-ups, and ambiguous or mixed questions. Passing requires **at least 90%** agreement with the expected outcome. Tests for invariants such as single-agent dispatch, isolation, and invalid routes are independently required, even if the overall accuracy threshold is met.

## 12. Delivery Milestones and Exit Gates

Milestones M1-M6 are implementation gates verified with deterministic fake model clients; no deployed endpoint or Azure login is required. Fakes verify application mechanics and context/instruction forwarding, not model answer quality or routing accuracy. The live KPI targets, infrastructure acceptance, and final demonstration remain mandatory in M7. Deployment cannot begin until application code, infrastructure templates, offline tests, and live evaluation/demonstration instructions are complete.

| Milestone | Product capability demonstrated | Exit gate |
|---|---|---|
| M0. Review | PRD and linked design accepted | Stakeholders approve scope and defaults; no code before approval. |
| M1. Foundation | Local host, model configuration, direct-request code, fake test support, and Bicep templates are ready | Offline foundation tests and Bicep validation pass without deployment or committed secrets. |
| M2. Specialists | Three agents have distinct instructions and registration | Offline representative requests verify instructions and prompt forwarding for each. |
| M3. Orchestration | Requests are routed and dispatched | Offline tests verify scripted valid routes, guarded single-specialist invocation, and invalid-route rejection. |
| M4. Interactive continuity | Conversation moves between specialists | Offline Architecture -> CSharp -> Architecture flow verifies context forwarding and isolation. |
| M5. Scheduling | A predefined prompt runs on an interval | Offline unattended execution, isolation, overlap behavior, and persisted result verified. |
| M6. Code readiness | Diagnostics, offline tests, routing dataset/runner, and demonstration instructions completed | Application code and infrastructure templates are complete; offline checks pass and live verification is ready to run. |
| M7. Deployment and live acceptance | Azure resources and developer access provisioned; real models exercise the complete POC | Current costs and preview approved; direct live request, P0 stories, KPI targets including 90%/30-case routing, and final demonstration pass. |

## 13. Risks, Assumptions, and Dependencies

| Item | Risk or assumption | Mitigation or decision |
|---|---|---|
| R-01 | Routing between Architecture and C# can be subjective for mixed prompts. | Use labeled examples, a primary-intent rule, and explicit clarification cases. |
| R-02 | Provider structured-output or token metadata may vary. | Pin compatible SDK/model versions; validate routing; mark unavailable token fields as unavailable. |
| R-03 | In-process schedules stop with the host. | Document as intentional POC behavior; do not promise durable scheduling. |
| R-04 | Stored scheduled answers may contain sensitive content. | Local Git-ignored output, no secrets in prompts, metadata-only telemetry by default. |
| R-05 | Long-running scheduled jobs can overlap. | Enforce one active run per job; record skipped occurrences. |
| D-01 | Subscription permissions, regional model availability/quota, and a local Azure developer identity are needed to provision and use the model resources. | Prepare parameterized templates offline; recheck availability/costs, preview deployments, and verify identity/RBAC in M7, after code readiness. |
| D-02 | Scheduler, output, and context stores can remain local for the POC. | Revisit only if a future production requirement is approved. |
| D-03 | Azure OpenAI and Foundry support different resource/project setup details. | Use provider-specific Bicep branches/modules and expose only provider-neutral endpoint/deployment outputs to the app. |

## 14. Decision Log and Review Checklist

| Decision | State |
|---|---|
| POC rather than production solution | Confirmed |
| Three agents: General, Architecture, C# Coding | Confirmed |
| Centralized orchestrator; one specialist per request | Confirmed |
| Interactive and scheduled invocation through one pipeline | Confirmed |
| Scheduled predefined prompt (Option A), not autonomous analysis (Option B) | Confirmed |
| .NET 10, Microsoft Agent Framework, console UI, local in-process scheduler | Proposed defaults in related plan; ratified when this PRD is approved |
| Azure infrastructure as code | Azure Bicep; support Azure OpenAI and Microsoft Foundry, provisioning either or both | Approved November 16, 2026 |
| Model access | Existing developer identity with least-privilege RBAC; public endpoint with Entra authentication | Approved November 16, 2026 |
| Local setup | Azure CLI/Bicep prerequisites, deployment preview, access verification and cleanup documented | Approved November 16, 2026 |
| Delivery sequencing | Complete code and offline verification in M1-M6; deploy and verify live behavior in M7 | Approved November 25, 2026 |
| Interval-based schedule, no cron or missed-run catch-up | Proposed POC boundary |
| Local result files and in-memory interactive sessions | Proposed POC boundary |

**Review approval checklist:** Confirm business goal and POC boundaries; agree to P0 user stories and 90%/30-case evaluation target; accept scheduled-query semantics and local data handling; approve proposed technology, infrastructure provisioning, identity/RBAC, and local endpoint defaults.

**Final approval status:** Approved. The infrastructure amendment was explicitly selected on November 16, 2026: Azure Bicep, support for Azure OpenAI and Microsoft Foundry, model resource/deployment provisioning, developer identity/RBAC, local setup/access verification, and public Entra-authenticated endpoints.

**Sequencing amendment (November 25, 2026):** The stakeholder directed that deployment occur at the end, once code is done. Offline implementation gates replace deployment-first prerequisites; live acceptance requirements are deferred to M7, not waived.

## 15. Supporting References

- Companion design: *Multi-Agent Orchestrator POC: Final Implementation Plan* (November 11, 2026).
- Microsoft Agent Framework overview: https://learn.microsoft.com/en-us/agent-framework/overview
- Agent Framework structured outputs: https://learn.microsoft.com/en-us/agent-framework/agents/structured-outputs
- Agent Framework observability: https://learn.microsoft.com/en-us/agent-framework/agents/observability
- .NET hosted services: https://learn.microsoft.com/en-us/dotnet/core/extensions/timer-service
