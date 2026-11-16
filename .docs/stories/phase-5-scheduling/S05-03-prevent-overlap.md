# S05-03: Skip overlapping occurrences

**Story:** As an operator, I want each job limited to one active run so a slow request cannot trigger concurrent copies of itself.

**Acceptance criteria**
- When a job is still active at its next trigger opportunity, that occurrence does not invoke the orchestrator and produces a `Skipped` outcome with its own request and job identifiers.
- The active-run guard is released after completion, failure, or cancellation so a later occurrence can run.
- Tests hold a run open across a trigger, verify no concurrent execution of that job and a recorded skip, then verify a subsequent occurrence can run.
- Overlap protection is scoped per job rather than globally blocking unrelated jobs.

**Dependencies:** S05-02, S05-04.  
**Traceability:** PRD FR-14, BR-06, AT-08; plan scheduler semantics.
