# S03-03: Dispatch one specialist and normalize outcomes

**Story:** As an evaluator, I want the orchestrator to execute a validated route and return a consistent outcome so no request silently invokes multiple specialists.

**Acceptance criteria**
- A valid route invokes exactly one registered specialist with the prompt and relevant supplied context, then returns its answer and routing information in the shared result.
- Clarification, invalid routes, provider errors, timeouts, and cancellation produce controlled statuses and sanitized diagnostics rather than an arbitrary specialist response.
- Model timeouts and transient retries are bounded and cancellation is propagated; no infinite automatic rerun occurs.
- Tests using fakes demonstrate exactly one specialist invocation for success and none for clarification or invalid routing.

**Dependencies:** S03-01, S03-02.  
**Traceability:** PRD FR-05–07, FR-19, KPI-02; plan phases 3 and section 9.
