# S05-02: Execute scheduled prompts through the orchestrator

**Story:** As an operator, I want enabled jobs to invoke the same orchestrator as the console so scheduled answers follow the same routing policy.

**Acceptance criteria**
- An in-process background worker triggers enabled jobs on their configured interval while the host runs, respecting `RunOnStartup`.
- Each occurrence submits the exact configured prompt through the shared request contract and orchestrator with `Source=Scheduled`, its job ID, a unique request ID, and a fresh independent session.
- A scheduled run cannot access interactive or prior scheduled history; an ambiguous prompt ends as `ClarificationRequired` without waiting for input.
- On shutdown active work receives cancellation, with a terminal outcome recorded when possible; restart does not replay missed occurrences.
- An unattended short-interval job demonstrates the normal route and specialist execution.

**Dependencies:** S05-01.  
**Traceability:** PRD FR-02, FR-11, FR-13, FR-15; plan section 7.
