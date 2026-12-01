# Multi-Agent Orchestrator POC: Final Implementation Plan

**Version:** 1.2 | **Date:** November 25, 2026 | **Status:** Approved for implementation; code-first sequencing amendment approved November 25, 2026
**Target platform:** .NET 10 / C#  
**Agent framework:** Microsoft Agent Framework (.NET)

---

## 1. Executive summary

Build a **local proof of concept (POC)** with a centralized orchestrator that receives a prompt, classifies its intent, delegates it to exactly one of three specialist agents, and returns or stores the specialist's response.

The effort includes repeatable Azure model-infrastructure provisioning with Bicep. It supports Azure OpenAI and Microsoft Foundry, provisions model deployments and the selected local developer's least-privilege access, and leaves the application itself running locally.

**Delivery order:** Complete the application code, infrastructure templates, and offline verification before deploying Azure resources. Deployment, developer access verification, live routing evaluation, and the end-to-end demonstration occur in the final phase.

The orchestrator can be invoked from **two entry points**:

1. **Interactive:** A user types a prompt into a console application.
2. **Scheduled:** An in-process scheduler supplies a **predefined prompt** at a configured interval. The scheduler does not autonomously discover work or decide what questions to ask.

Both entry points invoke the **same orchestrator implementation** and the same three agent definitions. The primary purpose is to prove **routing, delegation, scheduling, context behavior, and observability**, not to build a production agent platform.

### Core success demonstration

- The user asks a general question and receives a General Agent answer.
- The user asks about software design and receives an Architecture Agent answer.
- The user asks for C# code and receives a Coding Agent answer.
- A scheduled prompt executes without user interaction and stores its result.
- A multi-turn interactive conversation can switch agents while preserving relevant context.
- Each invocation is traceable by request ID, source, selected agent, duration, and token usage when the provider reports it.

## 2. Decisions: agreed versus proposed defaults

| Decision | Selection | Status |
|---|---|---|
| Project objective | Proof of concept | **Agreed** |
| Orchestration | Centralized orchestrator selects one specialist per request | **Agreed** |
| Specialist set | General, Software Architecture, C# Coding | **Agreed** |
| Invocation modes | Interactive and scheduled | **Agreed** |
| Scheduled behavior | Execute a predefined configured prompt (Option A) | **Agreed** |
| Shared execution | Both invocation modes use the same orchestrator | **Agreed** |
| Infrastructure as code | Azure Bicep | **Agreed** |
| Model infrastructure | Support Azure OpenAI and Microsoft Foundry; provision either or both by parameters | **Agreed** |
| Developer access | Existing Azure developer identity with least-privilege RBAC; no secrets in source | **Agreed** |
| Local connectivity | Public model endpoint with Entra authentication and RBAC | **Agreed** |
| Delivery sequencing | Complete code and offline verification first; deploy and verify live behavior in final Phase 7 | **Agreed November 25, 2026** |
| Language/runtime | C# / .NET 10 | Proposed and consistent with prior design |
| Agent SDK | Microsoft Agent Framework | Proposed and consistent with prior design |
| First interface | Local console | Proposed default |
| Model provider | Azure OpenAI and Microsoft Foundry, selected by configuration | **Agreed** |
| Scheduler | In-process .NET `BackgroundService` | Proposed default |
| Schedule syntax | Per-job recurring interval in minutes | Proposed default |
| Scheduler persistence | No recovery of runs missed while application is stopped | Proposed default |
| Interactive context | In-memory conversation sessions | Proposed default |
| Scheduled context | Fresh, independent session for every scheduled run | Proposed default |
| Scheduled results | Local files, with one result record per run | Proposed default |
| Telemetry | OpenTelemetry + structured application logs | Proposed default |

**Approval rule:** Proposed defaults become implementation decisions when this plan is approved. The infrastructure amendment, including Bicep, both provider options, developer RBAC, and public Entra-authenticated endpoints for local connectivity, was approved on November 16, 2026. On November 25, 2026, the stakeholder approved completing code before deployment; the revised phase gates below supersede the deployment-first sequence.

## 3. Architecture

```mermaid
flowchart TD
    U[Interactive Console] --> E[Shared Execution Contract]
    S[Scheduled Prompt Worker] --> E
    E --> O[Central Orchestrator]
    O --> C[Context Selection]
    C --> R[LLM Intent Router]
    R --> D{Validated Route}
    D -->|General| G[General Agent]
    D -->|Architecture| A[Software Architecture Agent]
    D -->|CSharp| CS[C# Coding Agent]
    D -->|Needs clarification or invalid| ERR[Controlled Outcome]
    G --> O
    A --> O
    CS --> O
    ERR --> O
    O --> RES[Result Dispatcher]
    RES -->|Interactive| U
    RES -->|Scheduled| F[(Local Result Store)]
    O --> T[Telemetry / Diagnostics]
    S --> T
```

### Key principle

**The orchestrator owns routing and execution.** The specialists are answer-generating agents. They do not select or directly invoke other specialists. A normal request requires **one router call and one specialist call**. A clarification or routing failure may require no specialist call.

### Component responsibilities

| Component | Responsibility |
|---|---|
| Console host | Read prompts and display response, chosen agent, and errors |
| Scheduled prompt worker | Trigger configured jobs; submit exactly the same request envelope used by console |
| Orchestrator | Acquire context; route; validate; invoke one specialist; produce normalized result |
| Intent router | Select `General`, `Architecture`, or `CSharp`, or indicate clarification |
| Agent registry | Restrict dispatch to the three registered agents |
| General Agent | General explanations, non-specialist questions |
| Architecture Agent | Architectural analysis, cloud design, patterns, ADR-style tradeoffs |
| C# Coding Agent | Code examples, debugging, testing, refactoring, C#/.NET APIs |
| Context store | Isolate interactive sessions and provide relevant prior turns |
| Result dispatcher | Present interactive answers and persist scheduled answers |
| Diagnostics | Capture routing decisions, durations, model usage, and errors |

## 4. Logical request and result contracts

These are **design contracts**, not source code or finalized class definitions.

### `ExecutionRequest`

- `RequestId`: unique identifier
- `Source`: `Interactive` or `Scheduled`
- `Prompt`: complete user or configured prompt
- `SessionId`: interactive session ID, or a new per-run ID for scheduled execution
- `JobId`: present for scheduled execution, otherwise absent
- `RequestedAtUtc`: submission timestamp
- `Cancellation`: ability to cancel execution

### `RoutingDecision`

- `AgentId`: `General`, `Architecture`, `CSharp`, or no target when clarification is required
- `Reason`: short, development-visible explanation
- `RequiresClarification`: true/false

The orchestrator validates this record **before** invoking a specialist. Unknown or malformed IDs are never dispatched.

### `ExecutionResult`

- `RequestId`, `Source`, `SessionId`, optional `JobId`
- `SelectedAgent`, `RoutingReason`
- `Status`: `Completed`, `ClarificationRequired`, `Failed`, `Cancelled`, or `Skipped`
- `ResponseText`: answer or controlled diagnostic
- `StartedAtUtc`, `CompletedAtUtc`, `ElapsedMs`
- Router and specialist `ModelId`, `InputTokens`, `OutputTokens` when available
- `ErrorCode` / sanitized error description where appropriate

## 5. Agent specialization and routing policy

| Input example | Selected agent | Reason |
|---|---|---|
| "Explain the sunk cost fallacy." | General | Broad knowledge question |
| "Should our service use Azure Service Bus or Event Grid?" | Architecture | Architecture and integration tradeoffs |
| "Write a .NET 10 C# consumer for Service Bus." | CSharp | Concrete implementation |
| "What are the risks of using a singleton here?" | Architecture, if prior design context supports it | Architecture evaluation |
| "Refactor this C# method to use async/await." | CSharp | Code modification guidance |
| "Now implement that design in C#." | CSharp | Follow-up to previous architectural decision |
| "Explain why this implementation is resilient." | Architecture | Design analysis, with prior code context |

### Router rules

1. Evaluate the current prompt along with **relevant interactive context**, not merely keywords.
2. Use a constrained structured output format supported by the configured model/client.
3. Validate the target against the fixed registry of three agents.
4. Reevaluate every interactive turn; do not bind an entire conversation to the first selected agent.
5. For a request with both design and implementation work, **select one primary agent only**. Default to Architecture if the emphasis is a design decision, or CSharp if the emphasis is code.
6. When the intent is genuinely ambiguous, request clarification in interactive mode. **Scheduled mode cannot ask a person in real time**: record `ClarificationRequired`, store the issue, and stop that run.
7. If structured routing output is malformed, retry the routing request at most once. On continued failure, return `Failed` without inventing an agent ID.

**Scope boundary:** A specialist may respond with text, diagrams, code samples, or recommendations, but will have no shell, repository-write, file-write, or code-execution tools in V1.

## 6. Interactive invocation flow

```mermaid
sequenceDiagram
    actor User
    participant Console
    participant O as Orchestrator
    participant Router
    participant Specialist
    participant History as In-memory History
    User->>Console: Enter prompt
    Console->>O: ExecuteAsync(Interactive, prompt, sessionId)
    O->>History: Get relevant context
    O->>Router: Classify prompt + context
    Router-->>O: Agent ID and reason
    O->>O: Validate route
    O->>Specialist: Run prompt + relevant context
    Specialist-->>O: Answer and usage
    O->>History: Append user turn and response
    O-->>Console: Normalized execution result
    Console-->>User: Show agent and answer
```

Interactive sessions are in memory only. The console may support a reset command for testing. A restart loses conversation history, which is acceptable for a POC.

## 7. Scheduled invocation flow

```mermaid
sequenceDiagram
    participant Worker as Background Scheduler
    participant Config as Job Configuration
    participant O as Orchestrator
    participant Router
    participant Specialist
    participant Store as Local Result Store
    Worker->>Config: Read enabled job + interval + prompt
    Note over Worker: Interval elapses while process is running
    Worker->>O: ExecuteAsync(Scheduled, prompt, new session, jobId)
    O->>Router: Classify configured prompt
    Router-->>O: Validated route
    O->>Specialist: Run configured prompt
    Specialist-->>O: Answer and usage
    O-->>Worker: Normalized result
    Worker->>Store: Save answer, status, and metadata
    Worker->>Worker: Emit completion summary/telemetry
```

### Scheduled job definition

Each job has the following configuration fields:

| Field | Description | POC example |
|---|---|---|
| `JobId` | Stable job identifier | `architecture-tip` |
| `Enabled` | Whether the schedule runs | `true` |
| `Prompt` | Exact text submitted to orchestrator | "Explain a useful software architecture tradeoff." |
| `IntervalMinutes` | Time between trigger opportunities | `5` for a demonstration |
| `RunOnStartup` | Whether to run immediately when host starts | `false` by default |

### Explicit scheduler semantics

- Scheduling happens **in process**, so jobs execute only while the console/host application is running.
- No missed-run catch-up occurs after the application has stopped.
- Every triggered job receives a **fresh session**; it cannot accidentally use the current interactive user's history.
- The same job cannot have two active runs at once. If its next interval occurs during an active run, **skip that occurrence** and emit a `Skipped` record.
- Transient model errors can receive a bounded retry. There is **no infinite automatic rerun**.
- If scheduled routing requires clarification, save that outcome rather than asking a nonexistent interactive user.
- A shutdown cancellation should stop active requests gracefully and record their terminal outcome when possible.
- V1 supports a **recurring interval**, not cron syntax, holidays, or calendar-clock scheduling. Specific local times such as 8:00 AM are a later enhancement.

### Scheduled results

Default local destination: `output/scheduled/` with one machine-readable result per run, keyed by `JobId` and `RequestId`. Include the complete specialist answer, status, timestamps, and selected agent. Console output may show a concise completion notification and output path, but should not interleave long scheduled answers with an interactive conversation.

**Security note:** The stored answer may contain the prompt and generated code or other sensitive text. Local result files should be excluded from source control; application telemetry should not capture full prompt or answer bodies by default.

## 8. Runtime and model configuration

| Area | POC approach |
|---|---|
| Target runtime | .NET 10 |
| Agent abstraction | Microsoft Agent Framework `AIAgent` and compatible chat client |
| Provider | Azure OpenAI / Microsoft Foundry initially; provider selection is configurable |
| Router | Dedicated, low-cost configurable model deployment, if available |
| Specialists | Agent-specific instructions; same model deployment is acceptable for all three at first |
| Host | .NET Generic Host with console loop and hosted scheduling worker |
| Authentication | Developer Azure identity for local testing; no credentials in source control |
| Model parameters | Deployment names, endpoint, timeout, maximum output and retry budget in configuration |
| Azure infrastructure | Parameterized Bicep provisions Azure OpenAI and/or Microsoft Foundry resources, model deployments, and least-privilege role assignments for the existing developer identity |
| Local access | Azure CLI/Bicep prerequisites, subscription selection, deployment preview, endpoint outputs, and identity access verification are documented |
| External tools | None in V1 |

Do not assume all framework add-on hosting packages are stable. The **core .NET Agent Framework SDK is GA**, while some hosting integrations remain prerelease. Pin specific package versions during implementation and verify compatibility with chosen Foundry/ Azure OpenAI endpoints. No HTTP agent-hosting package is needed for this console POC.

The Azure resources are reached through public service endpoints using Entra authentication and RBAC. Private networking, private endpoints, and deployment of the console application into Azure are not part of this POC.

## 9. Observability and operational safeguards

Use a request correlation ID across the entry point, router, and selected specialist. Record metadata in structured logs and OpenTelemetry spans.

### Minimum diagnostic fields

- Request ID and invocation source (`Interactive` / `Scheduled`)
- Job ID for scheduled invocations
- Selected agent and brief routing reason
- Router and specialist model identifiers
- Routing duration, specialist duration, total elapsed time
- Input/output tokens separately by router and specialist, **only when provided by the model/provider**
- Result status and sanitized error code

### Safeguards

- At most **one specialist call** for each successful request.
- Timeouts, cancellation, and bounded transient retries.
- Invalid routing decisions fail closed.
- No arbitrary dynamic agent registration by model output.
- No remote tool invocation or code execution.
- Prompt-injection resistance at boundary: the user prompt does not override system instructions or orchestrator dispatch policy.
- No model-usage cost estimates unless the implementation has verified current prices; token counts alone are sufficient for V1.

## 10. Test strategy and measurable acceptance criteria

### Offline implementation versus live acceptance

Phases 1-6 use deterministic fake model clients at the same model/agent boundaries used by the Azure providers. They require no deployed endpoint or Azure login. Verify instructions and context passed to each agent, structured-route validation, dispatch counts, scheduling, persistence, diagnostics, and failure behavior without real inference. Fakes are test support, not a replacement for the configured Azure providers or evidence of model answer quality.

Build the labeled routing dataset and evaluation runner before deployment. Scripted routing results verify the runner and orchestration mechanics only; they do not establish the 90% routing-accuracy target. Phase 7 must exercise the configured live model, verify authentication and SDK compatibility, run the real routing evaluation, and demonstrate the complete POC. Offline completion does not satisfy those final acceptance gates.

### Test classes

| Area | Test cases | Expected behavior |
|---|---|---|
| Routing | General, Architecture, CSharp, follow-ups, mixed requests | Correct agent selected |
| Router validation | Invalid ID, invalid schema, timeout | Controlled failure, no unauthorized dispatch |
| Interactive | Multiple turns switching specialties | Necessary prior context retained |
| Scheduled | Due interval runs configured prompt | Same orchestration pipeline as interactive |
| Scheduled isolation | Interactive conversation exists; scheduled job fires | Scheduled request has fresh independent context |
| Scheduled overlap | Same job still running at next tick | Next occurrence marked skipped; no duplicate run |
| Scheduled lifecycle | Host stopped and restarted | No claim of durable catch-up |
| Scheduled clarification | Ambiguous predefined prompt | Persist `ClarificationRequired`, do not block for input |
| Results | Completed, failed, cancelled, and skipped job | Inspectable local record |
| Instrumentation | Interactive and scheduled requests | Source, agent, usage, duration, and correlation ID recorded |
| Failure handling | Service errors and cancellation | Bounded behavior, readable errors |

### Acceptance gates

1. **At least 30 labeled routing prompts**, including multi-turn follow-ups and ambiguous/mixed-intent cases.
2. **At least 90% correct routing** against the agreed evaluation set. This is a POC target, not a production quality claim.
3. Every successful invocation dispatches to **one and only one** of the three registered specialists.
4. Interactive conversations can transition Architecture → CSharp → Architecture with relevant context preserved.
5. An enabled scheduled job fires while the application is running, executes the **configured prompt**, and stores its answer locally.
6. Scheduled prompts have **no inherited interactive session history** and scheduled jobs do not run concurrently with themselves.
7. Failure and clarification results from scheduled jobs are recorded without waiting for a user response.
8. Both entry points produce comparable telemetry, with source and job identifiers where applicable.
9. No credentials are committed and no agent runs or modifies generated C# code.
10. Complete a demonstration using **one prompt from each domain and one scheduled execution**.

## 11. Project structure: pragmatic for a POC

```text
multi-agent-orchestrator/
  infra/
    bicep/                        # Azure OpenAI / Foundry resources, deployments, and RBAC
  src/
    Orchestrator.Poc/                 # .NET 10 Generic Host, console, scheduler, configuration
      Agents/                       # General, Architecture, and CSharp instructions
      Orchestration/                # Router, orchestrator, agent registry, contracts
      Scheduling/                   # Job definitions and background worker
      Sessions/                     # In-memory interactive session store
      Results/                      # Result dispatcher and local file sink
      Diagnostics/                  # OpenTelemetry and structured logs
  tests/
    Orchestrator.Tests/             # Routing and lifecycle tests using fakes
  evaluations/
    routing-cases.jsonl             # Labeled evaluation dataset
  docs/
    plans/
      multi-agent-orchestrator-final-plan.md
  output/                            # Git-ignored local run artifacts
```

Start with one runtime project and one test project. Split into additional class libraries **only if implementation complexity warrants it**. Favor explicit interfaces at the orchestration and agent boundaries, not one abstraction per class.

## 12. Implementation milestones and exit gates

| Phase | Work | Completion criterion |
|---|---|---|
| **0. Approve plan** | Review this design and defaults | Approval received; **no code beforehand** |
| **1. Foundation** | Generic Host, model configuration, direct-request code, fake model test support, Bicep templates and setup docs | Host/configuration and direct requests are verified offline; Bicep templates validate without deployment |
| **2. Specialists** | Create three agent instructions and registration | Offline tests exercise representative requests and verify each agent's instructions and prompt forwarding |
| **3. Orchestrator** | Structured router, route validation, dispatch, result contract | Offline tests dispatch exactly one registered specialist for scripted valid routes and fail closed for invalid routes |
| **4. Interactive context** | In-memory sessions and pertinent conversation history | Offline Architecture -> CSharp -> Architecture flow verifies relevant context forwarding and session isolation |
| **5. Scheduled prompts** | BackgroundService, job configuration, job overlap handling, result persistence | Offline interval execution saves a result; isolation and overlap behavior are verified |
| **6. Diagnostics and offline evaluation** | Logs, spans, usage handling, labeled dataset, evaluation runner, failure tests, and demonstration instructions | Application code and infrastructure templates are complete; offline tests pass and live evaluation/demonstration commands are ready |
| **7. Deployment and live acceptance** | Review current availability/pricing and deployment preview; deploy model resources and RBAC; verify direct access; run live evaluation and demonstration | Live routing achieves at least 90% across at least 30 labeled cases; infrastructure and all POC acceptance gates pass |

**Stop gate after each phase:** Demonstrate the listed exit criterion before adding the next. Phases 1-6 have offline gates, not deployment or live-inference prerequisites. Only after Phase 6 code readiness may Phase 7 deployment begin, with explicit approval of the deployment preview and current costs. Avoid extra functionality until core POC behavior is verified.

## 13. Intentionally out of scope

- Multi-agent collaboration, sequential agent chains, handoffs, planning, or autonomous prompt generation
- Proactive information scanning and action recommendation (the previously discussed Option B)
- MCP servers, repository access, file editing by agents, and actual code execution
- ASP.NET Core APIs, Teams integration, browser UI, and Azure hosting for the console application
- Private networking/private endpoints, production landing zones, and high availability
- Entra ID authentication for an application endpoint
- Durable queueing, distributed coordination, missed-run replay, cron/calendar schedules
- Database-backed chat memory, long-term knowledge, RAG, and vector databases
- Production SLAs, complex policy enforcement, and cost analytics dashboards

## 14. POC demonstration script

Prepare these commands during Phase 6, but deploy and execute the live demonstration only in Phase 7 after all code and offline checks are complete. Recheck regional model availability, quota, and pricing at that time; earlier selections and estimates are not deployment approval.

1. Select the Azure subscription and region; review the Bicep deployment preview, provision the chosen Azure OpenAI and/or Foundry model resource/deployment, and verify developer RBAC.
2. Start the application and verify the configured model endpoint.
3. Submit **"What is Chesterton's Fence?"** in the console; verify `General` handles it.
4. Submit **"Design a resilient event-driven order processing service in Azure."**; verify `Architecture` handles it.
5. Submit **"Now implement the message consumer in C# for .NET 10."**; verify `CSharp` handles it and receives relevant architecture context.
6. Enable a scheduled job containing **"Describe one important C# async/await best practice."** at a short demonstration interval.
7. Keep the application running; verify the scheduled prompt is classified, answered by `CSharp`, and saved in `output/scheduled/`.
8. Check diagnostics and confirm `Source=Scheduled`, `JobId`, selected agent, model calls, elapsed time, and available token usage.
9. Show that scheduled results do not contain unrelated interactive-session history.

## 15. References and implementation cautions

- Microsoft Agent Framework overview: https://learn.microsoft.com/en-us/agent-framework/overview
- Microsoft Agent Framework v1.0 release announcement: https://devblogs.microsoft.com/agent-framework/microsoft-agent-framework-version-1-0/
- Agent Framework structured outputs: https://learn.microsoft.com/en-us/agent-framework/agents/structured-outputs
- Agent Framework observability: https://learn.microsoft.com/en-us/agent-framework/agents/observability
- Agent Framework .NET samples: https://github.com/microsoft/agent-framework
- Self-hosting and package maturity: https://learn.microsoft.com/en-us/agent-framework/hosting/self-hosting
- .NET hosted service guidance: https://learn.microsoft.com/en-us/dotnet/core/extensions/timer-service
- Microsoft Foundry Bicep resource deployment: https://learn.microsoft.com/en-us/azure/foundry/how-to/create-resource-template
- Microsoft Foundry role-based access control: https://learn.microsoft.com/en-us/azure/foundry/concepts/rbac-foundry

---

**Implementation status (December 1, 2026):** Phases 1-6 and their offline exit gates are complete. The shared orchestrator supports schema-constrained fail-closed routing, exactly-one specialist dispatch, isolated interactive history, predefined recurring scheduled jobs, overlap skipping, cancellation, and local result persistence. Correlated JSON logs and OpenTelemetry spans record safe routing categories, stage durations, sanitized errors, and supplied-only model usage without prompt/answer bodies. A versioned 36-case dataset and offline-tested `--evaluate-routing` runner are bundled with the application; live evaluation and demonstration commands are prepared in the root README. All 145 offline tests, formatting checks, Bicep build/lint, and example-parameter validation pass. Azure deployment (S01-02), direct live verification (S01-03), and final demonstration (S06-04) remain deferred to Phase 7. No Azure resources have been deployed, and offline results do not establish live SDK/service compatibility, routing accuracy, model compliance, or answer quality. The approved sequencing amendment and evidence are recorded in `.docs/stories/PROGRESS.md`.
