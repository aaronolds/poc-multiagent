# Architecture Document: Multi-Agent Orchestrator POC

**Source PRD:** [Multi-Agent Orchestrator Proof of Concept][prd], version 1.2

**Status:** Current implementation reference with separately labeled recommendations

**Baseline:** Repository source and checked-in evidence reviewed on December 1, 2026

**Evidence legend:** **Implemented** describes source behavior, not proof of live service behavior. **Recorded evidence** refers to previous verification in the [progress tracker][progress]. **Recommendation** proposes a change or practice that is not established by the current implementation. **Assumption** identifies an unverified operating condition. **Open** identifies a decision needing an answer.

**Verification boundary:** Phases 1-6 are recorded complete; Phase 7 deployment, access verification, live SDK/service compatibility, real routing accuracy, and the end-to-end demonstration remain pending. No Azure resource or live model verification is established by this document.

**Template applicability:** All 16 top-level architecture sections are retained. Sections 10.2-10.3 are collapsed as not applicable to a console application with no browser bundle. Sections 7.3 and 11.3 explain the absence of an event bus and CI/CD pipeline. Accessibility remains relevant to the console; no compliance certification is asserted.

## 1. Overview

### 1.1 Purpose

Explain how the approved requirements are implemented, where the system boundaries lie, and which constraints matter when evaluating or modifying the POC. This document complements, rather than replaces, the [PRD][prd], [approved implementation plan][design], and [operator instructions][readme].

### 1.2 Scope

The application accepts interactive prompts and predefined recurring prompts, routes each request to one of three specialists or a controlled outcome, and displays or persists the result. It includes local context management, configuration, diagnostics, evaluation tooling, and Bicep templates for Azure model infrastructure.

This is an as-implemented architecture with bounded recommendations, not a production redesign. The application stays local even when Azure model resources are provisioned.

### 1.3 Intended Audience

Engineering stakeholders can use sections 2-5 and 14-15 to review scope, decisions, risks, and missing evidence. Engineers and maintainers can use sections 4-13 and the source references to trace execution, investigate failures, and preserve behavioral invariants.

### 1.4 Definitions and Terminology

| Term | Meaning |
|---|---|
| Orchestrator | Application-owned routing, context selection, one-specialist dispatch, and result normalization |
| Router | LLM-backed classifier whose structured result is validated by application code |
| Specialist | Agent Framework agent named exactly `General`, `Architecture`, or `CSharp`; an in-process object, not a service |
| Request / session / job | One invocation / an interactive conversation or isolated scheduled occurrence / a configured recurring prompt |
| Outcome | `Completed`, `ClarificationRequired`, `Failed`, `Cancelled`, or `Skipped` |
| Model deployment | Configured Azure inference target; router and specialists can use different providers or deployments |
| Single dispatch | One application specialist invocation after a valid route; not an exactly-once remote-execution guarantee |

## 2. System Context

### 2.1 Business Context

[PRD sections 1-3][prd] define an evaluation of centralized orchestration across general knowledge, software architecture, and C#/.NET assistance. The POC must demonstrate specialty changes with retained context, unattended configured prompts, and comparable execution metadata without introducing a production platform.

### 2.2 Problem Statement

A single undifferentiated chatbot does not demonstrate independently instructed specialists, validated delegation, shared interactive/scheduled execution, or isolated conversation lifecycles. This system makes those boundaries explicit and testable while keeping infrastructure and operational commitments small.

### 2.3 Architecture Quality Goals

| Driver | Architectural interpretation | Evidence boundary |
|---|---|---|
| KPI-01: at least 90% correct on at least 30 cases | Versioned labeled dataset and real-router evaluation with provenance | Offline runner mechanics exist; live accuracy is pending |
| KPI-02: one specialist for successful routing | Fixed registry, validated routing, and no specialist replay | Offline invariant tests; not a provider delivery guarantee |
| KPI-03 / KPI-05: context handoff and isolation | Per-session memory; fresh scheduled envelopes; scheduled history bypass | Offline context-forwarding/isolation tests; live answer quality pending |
| KPI-04 / KPI-07: unattended execution and controlled failures | Shared execution contract, process-local timers, overlap skips, normalized outcomes | Hosted/scripted tests; live demonstration pending |
| KPI-06: traceability | Correlation identifiers, stage timings, metadata-only logs/spans | Offline diagnostics tests |
| KPI-08: reproducible model infrastructure | Parameterized Bicep, explicit developer RBAC, manual preview and verification | Template validation recorded; deployment/access pending |

There is no approved availability, throughput, or latency SLA. Measured execution durations inform later decisions; they are not evidence of a performance target being met.

### 2.4 Architecture Scope Exclusions

Consistent with [PRD section 10][prd], this iteration excludes agent collaboration, task discovery, tools/MCP, repository or shell access, generated-code execution, RAG, persistent conversation databases, distributed scheduling, queues, cron/calendar schedules, and missed-run recovery.

There is no web UI, public application API, Azure-hosted application, private networking, high availability, centralized audit platform, or production control plane. This document does not design those systems or authorize deployment.

## 3. Architectural Drivers

### 3.1 Requirement-to-Capability Mapping

The IDs below refer to [PRD section 6][prd]; acceptance scenarios remain in PRD section 11.

| Requirements | Capability and implementation | Relevant evidence |
|---|---|---|
| FR-01, FR-09 | Console intake, selected-agent display, and controlled feedback in `ConversationConsole` | [Console tests][console-tests] |
| FR-02 | Console and worker share `IExecutionOrchestrator.ExecuteAsync` | [Host][host], [worker tests][worker-tests] |
| FR-03, FR-05 | Schema/type/allowlist validation in `IntentRouter`; no fallback for unknown agents | [Orchestration tests][orchestration-tests], [routing evaluation][evaluation] |
| FR-04, FR-10 | Reroute each turn with session history at both model stages; reset/exit clears the session | [History][history], [orchestration tests][orchestration-tests] |
| FR-06 | One selected specialist; routed specialist transient replay disabled | [Orchestrator][orchestrator], [orchestration tests][orchestration-tests] |
| FR-07 | Clarification returns without a specialist; interactive question retained, scheduled question persisted | [Orchestrator][orchestrator], [worker tests][worker-tests] |
| FR-08 | Three fixed instruction sets with no external tools | [Registry][registry], [registry tests][registry-tests] |
| FR-11 | Scheduled requests reject explicit inherited context and bypass interactive history | [Orchestrator][orchestrator], [orchestration tests][orchestration-tests] |
| FR-12, FR-13 | Validated job definitions, optional startup run, per-job interval timers | [Scheduling configuration][schedule-options], [worker tests][worker-tests] |
| FR-14, FR-15 | Per-job active-run guard and no persisted scheduler state/catch-up | [Worker][worker], [worker tests][worker-tests] |
| FR-16 | Non-overwriting local JSON for all five outcomes when persistence succeeds | [Store][store], [store tests][store-tests] |
| FR-17, FR-18 | Shared result envelope, stage/model usage metadata, correlated logs/spans | [Contracts][contracts], [diagnostics tests][diagnostics-tests] |
| FR-19 | Validated configuration, bounded attempts, cancellation, sanitized terminal errors | [Model request][model-request], [orchestration tests][orchestration-tests], [direct tests][direct-tests] |
| FR-20 | Application telemetry excludes prompt/context/answer bodies and model-written reasons | [Diagnostics][diagnostics], [diagnostics tests][diagnostics-tests] |
| INF-01, INF-02 | Conditional Azure resources/deployments and scoped developer role assignments | [Bicep][bicep]; deployment/access still pending |
| INF-03, INF-04 | Manual setup/preview/cleanup guide; public HTTPS endpoints and Entra/RBAC, no key auth | [Infrastructure guide][infra-guide], [factory][factory]; live access still pending |

### 3.2 Non-Functional Requirements

| PRD NFR | Design pressure and current treatment | Follow-through |
|---|---|---|
| NFR-01: simplicity | One application host and one test project; no service-to-service boundaries | Sections 4.1, 5.1 |
| NFR-02: technology | .NET 10/C# and pinned Agent Framework packages | Sections 5.1, 14.1; live compatibility pending |
| NFR-03: configuration | Independent model settings and startup-bound job definitions | Section 7.4 |
| NFR-04: security | No agent tools; developer identity; configuration outside source for local values | Section 9; local operator remains trusted |
| NFR-05: isolation | Session-keyed history; scheduled history bypass and context rejection | Sections 4.5, 6.2 |
| NFR-06: observability | JSON logs and application-owned OpenTelemetry source with shared identifiers | Sections 5.7, 13.1 |
| NFR-07: reliability | Fail-closed routes, bounded retry/timeout behavior, cancellation, overlap skips | Sections 5.6, 7.4 |
| NFR-08: data handling | Git-ignored local results and metadata-only telemetry | Sections 6.3-6.4, 9.5; retention/access policy open in Q2 |
| NFR-09: model portability | Independent router/specialist configuration through a two-provider factory | Sections 5.3, 7.2; provider behavior needs live verification |
| NFR-10: infrastructure as code | Parameterized Bicep; no credentials required in committed parameters | Sections 11.2, 11.4; deployment reproducibility pending |

### 3.3 Constraints

The specialist set and routing identifiers are fixed. Specialists share the specialist model configuration and cannot call each other. The scheduler submits only configured prompts, and all runtime state is local to one process/machine.

Provider selection is `AzureOpenAI` or `Foundry`. Model/version/region/quota and pricing require a fresh Phase 7 review. Evaluation/beta SDK surfaces remain a compatibility risk even with pinned dependencies.

### 3.4 Assumptions

**Assumptions:** A trusted developer operates the host and controls its configuration and local output access. The selected model supports the structured output requested by the router, and the developer has approved data transfer to that configured Azure service.

These are not guarantees established by offline tests. Model compatibility and access must be checked in Phase 7; data classification and local handling expectations remain open in Q2 and Q4.

## 4. High-Level Architecture

### 4.1 Architectural Style

**Implemented:** A modular, single-process console application with a centralized orchestrator and LLM-backed agents. Host composition uses singleton services; the scheduler is a `BackgroundService`. Logical modules have explicit contracts and test seams but are not independently deployed.

The application, not an autonomous agent planner, decides whether execution can proceed and which registered specialist is invoked.

### 4.2 System Context Diagram

```mermaid
flowchart LR
    Dev["Evaluator / developer"] -->|"Prompts and configuration"| App["Local orchestrator application"]
    Ops["POC operator"] -->|"Predefined jobs and result inspection"| App
    App -->|"DefaultAzureCredential token acquisition"| Entra["Microsoft Entra ID"]
    App -->|"HTTPS inference with bearer token"| Models["Configured Azure OpenAI or Foundry model service"]
    App -->|"Local answers and metadata"| Dev
    App -->|"Scheduled JSON and evaluation reports"| Disk["Local output files"]
```

Entra and model services are external dependencies. Local output is intentional application data, not telemetry. A diagrammed Azure dependency represents a supported target, not an already deployed resource.

### 4.3 Container View

```mermaid
flowchart TB
    subgraph Local["Developer machine"]
        Host["One .NET console process"]
        Memory["In-process session history"]
        Files["output/scheduled and output/evaluations"]
        Console["Terminal: prompts, answers, JSON logs, optional spans"]
        Host --> Memory
        Host --> Files
        Console <--> Host
    end
    subgraph Azure["Azure model infrastructure: optional provider variants"]
        AOAI["Azure OpenAI account and model deployment"]
        Foundry["Foundry account, project, and model deployment"]
        Identity["Microsoft Entra ID"]
    end
    Host -->|"Token acquisition"| Identity
    Host -->|"Configured router/specialist inference"| AOAI
    Host -->|"Configured router/specialist inference"| Foundry
```

Bicep can provision either provider or both. Each router/specialist configuration chooses one provider and deployment; arrows do not imply every request calls both. History and local files are not separate database services. Source: [host][host], [factory][factory], [Bicep][bicep].

### 4.4 Component View

```mermaid
flowchart TD
    Program["Program: configuration and DI"] --> Console["ConversationConsole"]
    Program --> Worker["ScheduledPromptWorker"]
    Program --> Direct["DirectModelRequest"]
    Program --> Eval["RoutingEvaluation"]
    Console --> O["IExecutionOrchestrator / ExecutionOrchestrator"]
    Worker --> O
    Worker --> Store["IScheduledResultStore"]
    O <--> History["SessionHistory: interactive only"]
    O --> Router["IntentRouter"]
    Eval --> Router
    O --> Registry["SpecialistRegistry: General, Architecture, CSharp"]
    Router --> Run["AgentModelRequest"]
    O -->|"Selected specialist"| Run
    Direct --> Run
    Router -.-> Factory["IModelAgentFactory / ConfiguredAgentFactory"]
    Registry -.-> Factory
    Direct -.-> Factory
    Factory --> Agents["In-process Agent Framework agents"]
    Run --> Agents
    Agents --> Provider["Configured model service"]
    O --> Diag["ExecutionDiagnostics"]
    Worker --> Diag
    Store --> Disk["Local scheduled JSON"]
```

Solid arrows denote runtime use/data flow, not remote boundaries; dotted arrows denote agent construction. The host also configures JSON logging and OpenTelemetry. Direct verification bypasses routing/history/scheduling; evaluation uses routing but not specialist execution or interactive history.

### 4.5 Key Data Flows

**Interactive execution**

```mermaid
sequenceDiagram
    actor User
    participant C as ConversationConsole
    participant O as ExecutionOrchestrator
    participant H as SessionHistory
    participant R as IntentRouter
    participant S as Selected specialist
    User->>C: Prompt in current session
    C->>O: ExecutionRequest with fresh request ID
    O->>H: Get session snapshot
    O->>R: Current prompt and retained context
    R-->>O: Validated route or controlled routing error
    alt Clarification required
        O->>H: Append prompt and clarification question
        O-->>C: ClarificationRequired
    else Valid registered target
        O->>S: One invocation with same prompt/context
        S-->>O: Answer or model failure
        opt Completed successfully
            O->>H: Append prompt and answer
        end
        O-->>C: Completed, Failed, or Cancelled
    else Routing failed or cancelled
        O-->>C: Failed or Cancelled, no specialist
    end
    C-->>User: Agent and answer, question, or sanitized failure
```

Every turn is routed again. `/reset` clears the current session and creates another; `/exit`, EOF, cancellation, or host termination ends the conversation. The console releases its history on exit. Failed/cancelled turns do not enter history. Supplied internal context accepts only user/assistant roles; it does not authorize system/tool instructions.

**Scheduled execution**

```mermaid
sequenceDiagram
    participant T as Per-job timer
    participant W as ScheduledPromptWorker
    participant O as ExecutionOrchestrator
    participant F as ScheduledResultStore
    participant L as Logs / spans
    T->>W: Observed interval tick or optional startup trigger
    W->>W: Fresh request/session IDs and exact configured prompt
    alt Previous occurrence still executing or saving
        W->>W: Create Skipped outcome without orchestration
    else No active occurrence
        W->>O: Scheduled request with host cancellation
        Note over O: No interactive history read or write
        O-->>W: Completed, ClarificationRequired, Failed, or Cancelled
    end
    W->>F: Save terminal outcome with separate bounded write token
    alt Save succeeds
        F-->>W: Atomically published JSON path
        W->>L: Metadata and saved-path notification
    else Save fails or times out
        W->>L: Sanitized PersistenceFailure, no saved claim
    end
```

The per-job guard remains active through execution and result saving. Shutdown cancels active model work, then permits a best-effort terminal save with a separate five-second budget per write. Abrupt process termination cannot guarantee a final record.

`PeriodicTimer` provides in-process trigger opportunities, not a durable occurrence ledger; ticks can coalesce if the loop is delayed. There is no queue of every elapsed interval and no replay after restart. Scheduled clarification is a terminal result, never an interactive wait. Sources: [worker][worker], [store][store].

## 5. Core Design Decisions

The behavior below is **implemented**. Rationale is grounded in the approved design and POC constraints; alternatives are explanatory tradeoff analysis, not a record that every alternative received formal approval.

### 5.1 Technology Stack

| Choice | Rationale and tradeoff |
|---|---|
| C#/.NET 10 Generic Host | Meets NFR-01/02 with shared DI, logging, cancellation, and hosted scheduling; one process is a shared failure boundary |
| Microsoft Agent Framework `ChatClientAgent` | Reuses agent instructions and `IChatClient` integration; adds SDK/provider compatibility dependencies |
| Centrally pinned packages | Repeatable dependency selection; pins do not establish live service compatibility |
| xUnit and scripted chat clients | Deterministic production-path checks without credentials; cannot assess live answer quality |
| Bicep and manual Azure CLI workflow | Repeatable model infrastructure without hosting the application; operator approval/access remain necessary |

The [package manifest][packages] is authoritative for versions. Agent Framework packages are pinned at `1.0.0`; Foundry integration includes Azure SDK beta packages and adapters marked as evaluation APIs. The application project targets `net10.0`.

### 5.2 Data Storage Strategy

Interactive history uses an in-memory dictionary with synchronized access and independent snapshots. Scheduled outcomes use one local JSON file per job/request, and evaluation reports use one local JSON file per run.

A database would improve querying and retention management but is outside the POC requirement. Files avoid an additional service, not the need to protect disk contents. Atomic scheduled publication prevents readers seeing a partially written final file; it is not a transactional scheduler or a backup guarantee.

### 5.3 Integration Strategy

`IModelAgentFactory` isolates production agent construction from test clients. Router settings are independent from the shared specialist settings; a common deployment is permitted but not required.

Azure OpenAI uses its v1 chat-completions client path. Foundry uses a project client and model Responses API adapter. The abstraction supports those two configured paths, not arbitrary vendors with identical behavior. SDK automatic retries are disabled so application retry limits are not multiplied.

An alternative keyword router would avoid a model call but would not exercise the requested context-sensitive intent classification. A multi-agent chain would broaden capability but violate the one-specialist V1 boundary.

### 5.4 Authentication and Authorization

`DefaultAzureCredential` obtains the developer's credential; there is no application login, user-role system, or multi-tenant authorization boundary.

Bicep disables local/key authentication and grants the selected existing user **Cognitive Services OpenAI User** on the Azure OpenAI account and/or **Foundry User** on the Foundry project. These are intended scoped invocation permissions; successful live inference with those assignments remains a Phase 7 check.

Key-based authentication is not the selected design. Production identity hosting and policy enforcement are not implemented.

### 5.5 Scalability Approach

There is no horizontal-scaling design. One console handles turns sequentially, while enabled jobs can execute concurrently with the console and other jobs. Same-job non-overlap is local to one worker/process.

There is no global job concurrency limiter, cross-process lock, or shared quota manager. Starting another host can duplicate scheduled work. Long history increases input size and router/specialist token demand. **Recommendation:** Keep demonstrations to one host and a small explicitly reviewed job set; decide whether limits are needed through Q1 and Q3.

### 5.6 Reliability Approach

| Condition | Implemented behavior |
|---|---|
| Malformed routing JSON/schema | At most one additional routing round, then `InvalidRoute`; no specialist |
| Unknown agent or inconsistent clarification/target | Immediate controlled failure; no default specialist |
| Eligible transient model error | Router/direct application retry budget; HTTP 408, 429, 5xx, or transport failure without a status |
| Routed specialist failure | No specialist retry, regardless of configured specialist `MaxRetries` |
| Timeout | Per-attempt cancellation and bounded caller wait; controlled timeout failure, not automatic timeout retry |
| Caller/host cancellation | Cancelled outcome; no failed/cancelled interactive exchange retained |
| Same-job overlap | Separate `Skipped` record when saving is feasible; no second orchestrator invocation |
| Persistence failure | Sanitized diagnostic; no saved-file notification or durable retry queue |

Cancellation bounds the application's wait but cannot prove a remote model stopped processing or billing. Single dispatch is therefore an application invariant, not exactly-once distributed execution. The system has no circuit breaker, failover provider, durable execution checkpoint, or replay recovery.

### 5.7 Observability Approach

The host emits JSON application logs. OpenTelemetry subscribes only to the `Orchestrator.Poc` activity source; console span export is disabled unless `Diagnostics:ConsoleTracing` is true.

`execution` parents `router` and `specialist` spans. Scheduled work adds `scheduled` and `scheduled.persist`; overlap/persistence failures have correlated persistence spans. Evaluation creates `routing.evaluate` activities.

Correlation uses request/source/session identifiers and job ID when applicable. Records include status, selected agent, total/stage durations, sanitized error code, model deployment identifiers, and supplied token usage. Fixed categories replace model-written reasons in telemetry. No token cost estimate is generated.

## 6. Data Architecture

### 6.1 Domain Model

The [execution contracts][contracts] are the authoritative C# definitions.

| Record | Essential fields / responsibility |
|---|---|
| `ExecutionRequest` | `RequestId`, `Source`, `Prompt`, `SessionId`, optional `JobId`, `RequestedAtUtc`, `Cancellation`, optional explicit user/assistant `Context` |
| `RoutingDecision` | Nullable `AgentId`, non-empty `Reason`, `RequiresClarification`; clarification requires no target |
| `ExecutionResult` | Correlation/source/timestamps, `SelectedAgent`, `RoutingReason`, status, full `ResponseText`, total/router/specialist elapsed milliseconds, optional usage and sanitized error fields |
| `ModelUsage` | Configured deployment identifier and nullable input/output counts |
| `ScheduledJobOptions` | `JobId`, `Enabled`, `Prompt`, `IntervalMinutes`, `RunOnStartup` |
| Session exchange | User prompt and assistant answer or clarification, keyed by session ID |
| `RoutingEvaluationReport` | Dataset version/hash, run ID/timestamps, router configuration, case outcomes, aggregate score/failures |

Cancellation tokens and request message objects are execution inputs, not persisted scheduled result fields. Scheduled JSON stores the result, not a separate raw prompt field; answers and routing reasons may nevertheless echo input.

### 6.2 Data Lifecycle

Interactive messages are copied from retained history into both model stages along with the new prompt. Completed and clarification-required exchanges are appended; failures/cancellation are not. History is unbounded, memory-only, and cleared by console reset/exit or process restart.

Scheduled requests have fresh identifiers, empty inherited context, and no history-store interaction. The worker persists their terminal results, including unsuccessful outcomes when possible.

Scheduled files are named `<JobId>-<RequestId:N>.json` under `output/scheduled/`, relative to the host content root. A unique temporary file is serialized and flushed, then moved without overwriting the final path; temporary-file cleanup is best effort. This is atomic publication on the local filesystem, not guaranteed survival of a machine/storage failure.

Evaluation reports are named `routing-<RunId:N>.json` under `output/evaluations/`. They are created without overwriting but do not use the scheduled store's temporary-file publication protocol. Reports contain metadata/results, not prompt bodies, endpoint values, credentials, or model-written reasons.

### 6.3 Data Retention

**Implemented:** No disk retention for interactive sessions. Scheduled files and evaluation reports remain until manually removed; no cleanup/archival job exists. Both output directories are Git-ignored, which prevents routine tracking but is not an access-control or deletion policy.

**Recommendation:** Agree on local access, preservation needs, and a manual cleanup rule before using sensitive prompts (Q2). Do not promise backups, a retention period, or recovery objectives that have not been approved.

### 6.4 Data Privacy and Compliance

Prompt/history content crosses the local-machine boundary to the configured model service. Scheduled results and interactive output may contain sensitive text; telemetry intentionally carries metadata rather than bodies.

No regulated-data classification, compliance certification, provider retention guarantee, residency claim, or consent workflow is established. **Open:** Q4 covers permitted data and provider handling; configuration of a region alone is not a compliance determination.

## 7. API and Interface Design

### 7.1 Internal APIs

| Boundary | Contract and caller |
|---|---|
| Shared execution | `IExecutionOrchestrator.ExecuteAsync(ExecutionRequest)` returns `Task<ExecutionResult>` to console/worker |
| Routing | `IntentRouter.RouteAsync(messages, cancellationToken)` returns a decision or sanitized routing error |
| Model construction | `IModelAgentFactory.Create(settings, instructions, name)` returns an Agent Framework agent |
| Model execution | `AgentModelRequest.RunAsync(...)` applies output limits, per-attempt timeout, cancellation, optional response schema, and retry policy |
| Scheduled persistence | `IScheduledResultStore.SaveAsync(result, cancellationToken)` returns the saved path or throws to the worker |
| Session storage | `GetContext`, `AppendExchange`, and `Reset` operate on in-memory session IDs |

The orchestrator validates `ExecutionRequest` for a defined source, nonempty prompt, nonempty request/session GUIDs, and allowed context roles. Scheduled explicit context is rejected. The worker supplies valid job IDs; the store separately rejects invalid job/request identifiers.

### 7.2 External APIs

The application has no listening HTTP endpoint. External inference calls are outbound HTTPS using Entra bearer credentials through the configured Azure SDK path.

| CLI mode | Behavior | Configuration requirement |
|---|---|---|
| Default | Console conversation plus enabled scheduled jobs | Router and specialist |
| `--scheduled-only` | Host runs without reading stdin until shutdown | Router, specialist, at least one enabled job |
| `--direct` | One direct model request with generic assistant instructions; no routing/scheduling/history | Specialist; router may be omitted |
| `--evaluate-routing` | Versioned dataset through router only; report and score | Router and specialist settings required by shared registry construction; no specialist inference |

Flags above are mutually exclusive. `/reset` and `/exit` are conversation commands, not model prompts. See [README commands][readme] for setup and execution rather than treating this document as a duplicate runbook.

### 7.3 Event Contracts

There is no application event bus, broker, webhook, or durable event schema. Timer ticks are in-process triggers. `ExecutionResult` is the shared result contract and scheduled JSON payload; there is no persisted result schema-version field today.

**Recommendation:** If external consumers begin depending on result files, first decide compatibility/versioning expectations (Q7); do not assume public API stability from the current record shape.

### 7.4 Error Handling and Validation

Router output must have exactly the expected properties (`agentId`, `reason`, `requiresClarification`) with valid types, no extra/duplicate fields, and a non-blank reason of at most 512 characters. Non-clarification targets must match the registry exactly; clarification requires a null target. A schema request to the model is reinforced with application-side validation.

Model settings require an absolute HTTPS endpoint, a deployment name, a recognized provider, timeout of 1-600 seconds, output limit of 1-32768 tokens, and retry count of 0-5. Defaults in code are 60 seconds, 1024 output tokens, and zero retries; checked-in settings deliberately lack a usable endpoint/deployment.

Scheduling binds strictly at startup, including disabled definitions. Job IDs must be unique ignoring case, 1-64 ASCII letters/digits/hyphens/underscores, starting with a letter or digit. Prompts must be nonempty. Intervals must be finite and represent 1-4294967294 milliseconds, expressed in minutes. `RunOnStartup` defaults false; an omitted interval defaults to five minutes. Configuration changes require restart.

Normalized error codes include `InvalidRequest`, `InvalidRoute`, `Cancelled`, `ModelTimeout`, `AuthenticationFailure`, `ConfigurationError`, `ProviderFailure`, and `ExecutionFailure`. Worker-generated conditions also use `JobAlreadyRunning` and `PersistenceFailure`. Raw provider exceptions are not returned as diagnostics.

For routing evaluation, exit 0 means at least 90% correct across at least 30 cases with no execution failures; exit 1 means the run did not meet that gate; exit 2 covers configuration/dataset/report-I/O problems. Console configuration errors also exit 2. Outcome statuses are richer than process exit codes and should be used for per-request analysis.

## 8. Accessibility

### 8.1 Compliance Standard

No accessibility standard or conformance level is specified by the PRD. This console-only POC does not assert WCAG or other compliance. A formal target, if needed, requires an explicit decision (Q5).

### 8.2 Assistive Technology Support

**Implemented:** Text prompts and responses, keyboard commands, and no application-mandated pointer interaction or color-only status cue. Screen-reader behavior depends on the terminal and has not been established by the repository tests.

### 8.3 Accessibility Testing Approach

**Recommendation:** Manually check keyboard-only prompt/reset/exit operation, status readability, long responses, and a selected screen-reader/terminal combination. Review redirected output and avoid enabling console trace export during usability checks unless diagnostics are the subject.

### 8.4 Known Limitations

Scheduled completion messages and JSON logs share terminal output with the conversation; verbose trace export can interleave further. Markdown/code answers are plain text, without a specialized accessible renderer. Automated console tests verify lifecycle/output behavior, not assistive-technology usability.

## 9. Security Architecture

### 9.1 Threat Considerations

Trust boundaries exist between operator-controlled configuration, untrusted prompt/history content, model-generated routing/answers, remote inference, and local persisted output.

Application-side allowlisting prevents arbitrary dispatch targets, and agents receive no tools with which to execute code, edit repositories, or invoke other agents. Domain instructions treat supplied content as task data. These controls limit executable capability; they do not prove model instruction compliance or prevent harmful/misleading generated text.

The local developer is trusted to configure endpoints and jobs. Validation requires HTTPS but does not enforce an Azure hostname allowlist. Output text is untrusted; displaying or saving generated code is not approval to execute it. There is no multi-user isolation or sandbox within the application.

### 9.2 Identity and Access Management

Use the existing developer identity through `DefaultAzureCredential`, with the resource/project role scopes described in section 5.4. Provisioning permissions are separate from inference permissions and may be broader; the [infrastructure guide][infra-guide] describes prerequisites.

No application session identity maps to Entra users: `SessionId` is a conversation-isolation key, not an authentication credential. Foundry's system-assigned resource identity does not host or replace the local application's developer credential.

### 9.3 Secrets Management

Environment variables or local .NET user secrets carry local configuration; checked-in settings contain no credentials. The application uses no configured inference API key, and Bicep disables local authentication.

**Recommendation:** Keep deployment parameters local, do not commit credentials or sensitive answers, and remember that .NET user secrets are a development convenience, not an encrypted production secret store. Do not copy tokens or raw exceptions into demonstration evidence.

### 9.4 Encryption

Model endpoint validation requires HTTPS, and bearer credentials travel through provider clients. Local scheduled/evaluation files and process memory have no application-managed encryption.

Filesystem permissions and any disk encryption are operator/environment responsibilities, not controls provisioned by this repository. No private endpoint or additional application-layer encryption is implemented.

### 9.5 Audit and Logging

Application logs/spans exclude prompt/context/answer bodies, credentials, and raw provider exceptions. Model-written routing reasons can echo private input, so telemetry substitutes `General knowledge`, `Software design`, `C# implementation`, or `Clarification needed`.

Full answers and original routing reasons remain intentional console/result output. Logs are not a tamper-evident audit store. Provider/framework sensitive-body logging is not enabled; adding new activity sources or exporters needs a privacy review rather than assuming these boundaries carry over automatically.

## 10. Performance Budget

### 10.1 Response Time Targets

[PRD section 8][prd] imposes no hard latency SLA. Current controls are request limits, not achieved response-time targets:

| Control | Implemented budget / interpretation |
|---|---|
| Model attempt | Configurable timeout; default 60 seconds, allowed 1-600 |
| Model output | Default 1024 tokens; allowed 1-32768, subject to provider/model support |
| Transient retry delay | Exponential application backoff starting at 250 ms, capped at 4000 ms per delay |
| Router | Up to two routing rounds for malformed output, each with its own configured transient retry allowance |
| Routed specialist | One attempt; no replay |
| Scheduled result save | Separate best-effort five-second caller wait per write |

With router retry limit `R`, there can be up to `2 * (R + 1)` router attempts before a specialist attempt. This is an upper bound on application calls, not a promised end-to-end latency: authentication, request construction, scheduling, and remote cancellation behavior add uncertainty. There is no overall request deadline beyond cancellation and the stage/attempt limits.

**Recommendation:** Use Phase 7 evidence to review total/router/specialist distributions and context size before proposing latency or concurrency targets (Q1, Q3, Q6). Do not substitute offline scripted timings for service measurements.

### 10.2 Bundle Size Budgets / 10.3 Core Web Vitals Targets

Not applicable: no browser application, JavaScript bundle, or web page is delivered. Console/publish artifact size and usability may matter operationally, but no numeric budget is defined.

### 10.4 Monitoring and Enforcement

Monotonic elapsed measurements capture total and model-stage time, including stage retries. Provider-supplied token counts are nullable; missing values are not recorded as zero. Available usage is not a complete billing ledger for failed or remotely continuing attempts.

There are no percentile dashboards, automated performance gates, or load-test thresholds. Current automated checks enforce bounded behavior, not throughput or a production latency claim.

## 11. Deployment Architecture

### 11.1 Environments

| Environment | Application location | Model dependency | Verification status |
|---|---|---|---|
| Offline development/tests | Developer/test machine | Test-only scripted `IChatClient` instances | Recorded Phase 1-6 evidence |
| Live POC | Developer machine | Approved Azure model deployment(s) | Phase 7 pending |

There are no defined staging/production application environments. Scripted responses are test-only, not an offline interactive application mode.

### 11.2 Infrastructure

The resource-group-scoped [Bicep template][bicep] takes region, selected provider(s), account/project names, model format/name/version, deployment SKU/capacity, and an existing developer principal ID.

| Provider variant | Resources and access |
|---|---|
| Azure OpenAI | OpenAI account, model deployment, user role assignment at account scope |
| Foundry | AI Services account with project management/system identity, project, account model deployment, user role assignment at project scope |
| Both | Both variants; application configuration still selects each stage's target |

Both variants enable public network access and disable local/key authentication. Deployment outputs supply endpoints and deployment names; empty outputs indicate unselected variants. The template does not create the developer identity, host the application, manage local output, or provision private networking.

### 11.3 CI/CD Pipeline

No CI/CD workflow is present in the tracked repository. Validation, deployment preview, release, and live acceptance are manual. **Recommendation:** Use the existing documented checks during review; any future CI automation is a separate decision and is not described as an existing capability.

### 11.4 Release Strategy

The approved sequence completes code/offline checks first, then requires current model availability/quota/pricing review and explicit deployment-preview approval before provisioning. Direct provider access precedes routed live evaluation and the interactive/scheduled demonstration.

Use the [infrastructure guide][infra-guide] and [Phase 7 checklist][demo] for exact commands and retain sanitized evidence in the progress tracker. Historical parameter selections or prices are not current approval. Document generation does not authorize an Azure write or inference call.

### 11.5 Rollback Strategy

No automated rollback exists. **Recommendation:** Preserve the previous application revision and non-secret configuration before a change, stop the host, restore that known configuration/revision, rerun offline checks, and repeat necessary live compatibility checks.

In-memory sessions and missed schedule opportunities are not recoverable through rollback. Protect needed local result files separately. Infrastructure changes need their own reviewed preview; deleting a resource group is cleanup, not safe rollback, and must never target a shared group.

## 12. Testing Strategy

### 12.1 Testing Approach

Tests use production orchestration and Agent Framework agents backed by scripted test-only chat clients. This exercises instructions, message/context propagation, schema handling, and outcomes without Azure credentials.

The [progress tracker][progress] records 145 passing tests at the Phase 6 gate. That is historical evidence, not a fresh run associated with this document. Current test source is authoritative for coverage; tests do not establish real model accuracy or SDK/service compatibility.

### 12.2 Unit and Integration Coverage

| Area | Existing evidence |
|---|---|
| Configuration and model requests | Validation, prompt/limit forwarding, retry bounds, cancellation, timeout, sanitized errors in [configuration tests][config-tests] and [direct tests][direct-tests] |
| Specialist boundaries | Fixed registry/instructions and no supplied tools in [registry tests][registry-tests]; not a proof of live instruction compliance |
| Orchestration/history | All targets, invalid routes, one dispatch, cross-specialty context, isolation/reset, clarification, no specialist replay in [orchestration tests][orchestration-tests] |
| Scheduler/storage | Deterministic timers, overlap, restart semantics, all statuses, actual files, bounded shutdown writes, persistence failures in [worker tests][worker-tests] and [store tests][store-tests] |
| Diagnostics/evaluation | Exported OpenTelemetry/log correlation and privacy; scoring, cancellation denominator, report provenance in [diagnostics tests][diagnostics-tests] and [evaluation tests][evaluation-tests] |

The factory seam allows both provider configurations to reach the test boundary without exercising actual Azure SDK transport/service compatibility.

### 12.3 End-to-End Testing

Offline hosted scenarios combine real orchestration, Agent Framework objects, interval triggering, and filesystem persistence with scripted inference. They establish application integration, not end-to-end live model behavior.

Pending Phase 7 acceptance includes direct authenticated inference, live routing evaluation, the `General` example, `Architecture -> CSharp -> Architecture` context handoff, scheduled output, unattended mode, and comparable telemetry.

The versioned [36-case dataset][dataset] includes eight cases per domain and four each for multi-turn, mixed-intent, and ambiguity. Cases run independently with curated context; specialists are not called. Reports identify dataset version/SHA-256 and router settings. At least 90% correct on at least 30 cases with no failures/unrun cases is required; failed and unrun cases cannot disappear from the denominator.

### 12.4 Performance and Load Testing

Current tests cover bounded waits, failure termination, and overlap behavior, not sustainable load. No formal performance/load suite or numeric service threshold exists. **Recommendation:** Measure the approved live demonstration first; address context/concurrency limits before expanding workload.

### 12.5 Security Testing

Existing non-functional tests check allowlist/schema enforcement, absence of agent tools, role restrictions on supplied context, session isolation, safe file identifiers, and telemetry/error sanitization.

These are boundary tests, not a penetration test, exhaustive adversarial-model evaluation, or compliance audit. Prompt-injection-resistant model behavior cannot be concluded from scripted responses.

### 12.6 Test Environments

The documented offline application command is `dotnet test MultiAgentOrchestrator.slnx`. Infrastructure preparation uses Bicep build/lint and example-parameter compilation without deployment, as documented in the [infrastructure guide][infra-guide].

Live checks require approved resources, the signed-in developer identity, endpoint/deployment configuration, quota, and network access. No dependency installation, cloud operation, or live test is required merely to maintain this document.

## 13. Operational Concerns

### 13.1 Monitoring and Observability

Inspect JSON logs and optionally console spans using request/source/session/job correlation. Scheduled notifications contain outcome metadata and saved path, not long answers. Examine full scheduled answers only in the local result files.

Startup configuration must be valid; jobs are read once and configuration changes need restart. Normal console mode stops scheduling on exit/EOF/shutdown. `--scheduled-only` intentionally remains active without console input until host shutdown.

### 13.2 Alerting

There are no automated alerts, metrics backend, or operator paging integrations. Persistence failures and controlled outcomes are visible only where local output is observed or captured.

**Recommendation:** During demonstrations, explicitly inspect failed/skipped outcomes and save failures rather than equating an active process with successful job delivery.

### 13.3 Incident Response

**Recommendation:** Correlate a failure by request/job ID and sanitized error code, check configuration and developer access without copying secrets, and inspect local storage permissions/free space for persistence errors. Re-run direct verification only after live access is approved.

For a long conversation approaching context limits, use `/reset`; that deliberately loses its context. Disable an unsuitable job in configuration and restart rather than editing orchestration code. Review a prompt before resubmitting: a timeout does not prove the provider did no work, and the application has no replay/deduplication ledger.

### 13.4 Backup and Disaster Recovery

No backup system, recovery-time objective, or recovery-point objective is defined. Process loss discards conversations and scheduler state. Local file loss loses stored outcomes; shutdown saves are best effort.

**Recommendation:** Preserve only approved, necessary demonstration evidence in an access-controlled location. Decide retention and any backup need through Q2 rather than implying durability from successful local writes.

### 13.5 Capacity Planning

Capacity depends on router/specialist deployments, context length, generated tokens, retry settings, interval lengths, and concurrent jobs. There is no application cost estimator or quota reservation.

**Recommendation:** Recheck current regional model availability, retirement notices, quota, and pricing before Phase 7. Keep deployment capacity and scheduled frequency intentional; the single-job guard does not cap total calls across jobs or hosts. Q1, Q3, and Q6 govern any additional POC limits.

## 14. Risks and Tradeoffs

### 14.1 Key Risks

| Risk | Consequence | Current treatment / next step |
|---|---|---|
| Live provider behavior unverified | Auth, structured output, or SDK adapter may fail despite offline tests | Phase 7 direct and routed checks; do not claim readiness early |
| Live classification/answer quality unmeasured | Correct mechanics may still produce poor routing or unusable answers | Real-router dataset and context demonstration; retain provenance |
| Unbounded conversation history | Memory/token growth, context overflow, latency/cost pressure | Manual reset; decide a POC policy in Q1 |
| Sensitive local results | Disclosure or unintended retention | Git exclusion and metadata-only telemetry do not protect files; Q2/Q4 |
| Process-local timers and overlap control | Lost opportunities on downtime, duplicates across hosts | Explicit single-host POC boundary; no recovery promise |
| Concurrent jobs share quotas | Throttling and long-running/skipped occurrences | Bounded retries and per-job guard; Q3 |
| SDK evaluation/beta surfaces and model lifecycle | Compatibility drift or retired deployments | Pinned packages, current Phase 7 selection review, live verification |
| Best-effort persistence | A terminal outcome may never reach disk | Sanitized error reporting, bounded writes; no durable requeue |

### 14.2 Technical Debt

There is no history budget/summarizer, global concurrency limiter, output cleanup policy, result-schema version, automated CI, or live compatibility evidence yet. These are explicit POC limitations or pending acceptance, not commitments to build production features.

Operational debt most relevant before broader use is deciding data handling, context growth, workload limits, and ownership of repeatable live evidence. Recommendations remain separate from the implemented baseline.

### 14.3 Tradeoff Analysis

| Decision | Benefit | Cost / alternative |
|---|---|---|
| One host rather than services | Small setup and shared execution path | Shared failure boundary; services would add deployment/network contracts without a POC need |
| LLM router with allowlist validation | Context-aware classification with bounded targets | Extra call and probabilistic quality; keyword rules are cheaper but less expressive |
| No specialist replay | Preserves application single dispatch | Transient specialist failures surface immediately instead of being retried |
| Full memory-only conversation | Simple specialty handoff without persistence | Unbounded context and restart loss; budgeting/storage require explicit policy |
| Process-local interval scheduler | No scheduler infrastructure | No durable delivery, calendar semantics, or cross-host coordination |
| Local JSON outcomes | Inspectable, dependency-free evidence | Sensitive files, manual retention, no transactional execution ledger |
| Metadata-only telemetry | Lower risk of leaking prompt/answer bodies | Less content detail for debugging; intentional outputs need separate protection |
| Entra/public endpoints | No inference keys; convenient local access | Requires approved Azure identity/network access; not a private-network production topology |

## 15. Open Questions

These are unresolved decisions, not claims that implementation is blocked. Known Phase 7 deployment/live-verification gates remain required independently of these questions.

| ID | Question | Why it matters / section |
|---|---|---|
| Q1 | Should the POC enforce a context/turn budget, or retain manual `/reset` as its only control? If bounded, reject, truncate, or summarize? | Changes handoff behavior and input cost; sections 5.5, 6.2, 10 |
| Q2 | What local access restrictions, cleanup/retention rule, and evidence-preservation or backup practice are required? | Sensitive outputs currently persist until removed; sections 6.3, 9.4, 13.4 |
| Q3 | Is a global concurrency limit needed for the intended enabled-job count and model quota? | Per-job overlap protection does not bound total pressure; sections 5.5, 13.5 |
| Q4 | What prompt/output data classification and provider handling are acceptable for the live demonstration? | No compliance, residency, or provider-retention determination exists; sections 3.4, 6.4 |
| Q5 | Which terminal/assistive-technology combination, if any, must be supported, and is a formal accessibility target required? | Current tests do not establish usability or conformance; section 8 |
| Q6 | What observed live latency/token profile is acceptable for POC use, and should it lead to explicit limits? | No approved SLA or measured service budget; sections 10, 13.5 |
| Q7 | Will result files have consumers that require a versioned schema and compatibility policy? | Current JSON is an unversioned local record contract; section 7.3 |

## 16. Appendix

### 16.1 ADR Summary Table

No standalone ADR files are created. These are inline summaries of the implemented choices described in section 5, not newly approved production decisions.

| Local reference | Choice | Status / location |
|---|---|---|
| D1 | Single local .NET host with shared execution contract | Implemented; sections 4.1, 7.1 |
| D2 | Validated LLM routing to a fixed three-agent registry | Implemented; sections 4.4, 5.3, 7.4 |
| D3 | No routed specialist replay or agent tools/collaboration | Implemented; sections 5.6, 9.1 |
| D4 | In-memory interactive sessions and isolated scheduled requests | Implemented; sections 4.5, 6.2 |
| D5 | Process-local intervals and local non-overwriting scheduled JSON | Implemented; sections 4.5, 5.2 |
| D6 | Independent two-provider model configuration with Entra identity | Implemented paths; live verification pending; sections 5.3-5.4 |
| D7 | Metadata-only logs and opt-in console span export | Implemented; sections 5.7, 9.5 |
| D8 | Parameterized Azure model infrastructure, local application | Templates implemented; deployment pending; section 11 |

### 16.2 References

| Source | Authority / use |
|---|---|
| [Markdown PRD][prd] | Approved requirements, success measures, scope, and constraints; the `.docx` is an earlier export |
| [Final implementation plan][design] | Approved design intent and delivery sequencing |
| [Milestone progress][progress] | Recorded offline evidence and outstanding live gates |
| [Application README][readme] / [Phase 7 checklist][demo] | Configuration, commands, privacy notes, and demonstration procedure |
| [Infrastructure guide][infra-guide] / [Bicep][bicep] | Operator workflow and actual resource definitions |
| [Host][host] / [project][project] / [packages][packages] | Composition, runtime target, and pinned dependencies |
| [Contracts][contracts] / [orchestrator][orchestrator] / [router][router] / [registry][registry] | Execution model, dispatch, and instruction boundaries |
| [History][history] / [console][console] | Conversation lifecycle |
| [Factory][factory] / [model request][model-request] / [error mapping][errors] | Provider integration and bounded failure behavior |
| [Model settings][model-options] / [job settings][schedule-options] / [job validator][schedule-validator] | Configuration limits and defaults |
| [Worker][worker] / [store][store] / [scheduling registration][scheduling-registration] | Timer lifecycle, persistence, and output root |
| [Diagnostics][diagnostics] / [evaluation][evaluation] / [dataset loader][dataset-loader] / [dataset][dataset] | Telemetry, scoring, provenance, and labeled cases |
| [Test project][tests] / [Git exclusions][gitignore] | Behavioral evidence and local-output exclusion |

### 16.3 Future Considerations

Only if a later scope explicitly requires them: durable state/scheduling, distributed locks or queues, hosted application identity, private networking, centralized observability/alerting, stronger data governance, and user-facing accessibility requirements would need a separate design.

Adding tools, code execution, agent collaboration, retrieval, or a public API changes the present trust/dispatch boundaries and requires fresh requirements and review. None is approved or implied by this document.

[prd]: multi-agent-orchestrator-prd.md
[design]: multi-agent-orchestrator-final-plan.md
[progress]: stories/PROGRESS.md
[readme]: ../README.md
[demo]: ../README.md#phase-7-demonstration-checklist-prepared-not-yet-executed
[infra-guide]: ../infra/README.md
[bicep]: ../infra/main.bicep
[host]: ../src/Orchestrator.Poc/Program.cs
[project]: ../src/Orchestrator.Poc/Orchestrator.Poc.csproj
[packages]: ../Directory.Packages.props
[contracts]: ../src/Orchestrator.Poc/Orchestration/ExecutionContracts.cs
[orchestrator]: ../src/Orchestrator.Poc/Orchestration/ExecutionOrchestrator.cs
[router]: ../src/Orchestrator.Poc/Orchestration/IntentRouter.cs
[registry]: ../src/Orchestrator.Poc/Agents/SpecialistRegistry.cs
[history]: ../src/Orchestrator.Poc/Orchestration/SessionHistory.cs
[console]: ../src/Orchestrator.Poc/Interaction/ConversationConsole.cs
[factory]: ../src/Orchestrator.Poc/Models/ConfiguredAgentFactory.cs
[model-request]: ../src/Orchestrator.Poc/Models/AgentModelRequest.cs
[errors]: ../src/Orchestrator.Poc/Models/ModelRequestErrors.cs
[model-options]: ../src/Orchestrator.Poc/Configuration/ModelOptions.cs
[schedule-options]: ../src/Orchestrator.Poc/Configuration/SchedulingOptions.cs
[schedule-validator]: ../src/Orchestrator.Poc/Configuration/SchedulingOptionsValidator.cs
[scheduling-registration]: ../src/Orchestrator.Poc/Scheduling/SchedulingServiceCollectionExtensions.cs
[worker]: ../src/Orchestrator.Poc/Scheduling/ScheduledPromptWorker.cs
[store]: ../src/Orchestrator.Poc/Scheduling/ScheduledResultStore.cs
[diagnostics]: ../src/Orchestrator.Poc/Diagnostics/ExecutionDiagnostics.cs
[evaluation]: ../src/Orchestrator.Poc/Evaluation/RoutingEvaluation.cs
[dataset-loader]: ../src/Orchestrator.Poc/Evaluation/RoutingDataset.cs
[dataset]: ../evaluations/routing-cases.v1.jsonl
[tests]: ../tests/Orchestrator.Tests
[config-tests]: ../tests/Orchestrator.Tests/Configuration
[direct-tests]: ../tests/Orchestrator.Tests/Models/DirectModelRequestTests.cs
[registry-tests]: ../tests/Orchestrator.Tests/Agents/SpecialistRegistryTests.cs
[orchestration-tests]: ../tests/Orchestrator.Tests/Orchestration/ExecutionOrchestratorTests.cs
[console-tests]: ../tests/Orchestrator.Tests/Interaction/ConversationConsoleTests.cs
[worker-tests]: ../tests/Orchestrator.Tests/Scheduling/ScheduledPromptWorkerTests.cs
[store-tests]: ../tests/Orchestrator.Tests/Scheduling/ScheduledResultStoreTests.cs
[diagnostics-tests]: ../tests/Orchestrator.Tests/Diagnostics/ExecutionDiagnosticsTests.cs
[evaluation-tests]: ../tests/Orchestrator.Tests/Evaluation/RoutingEvaluationTests.cs
[gitignore]: ../.gitignore
