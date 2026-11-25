# S06-03: Verify failure and lifecycle safeguards

**Story:** As an operator, I want failure and lifecycle behavior tested so scheduled and interactive requests fail safely and remain observable.

**Acceptance criteria**
- Automated tests cover malformed schema, unknown agent ID, bounded malformed-output retry, provider timeout and transient error, and cancellation; invalid routing never invokes a specialist.
- Tests cover scheduled clarification, isolation from interactive history, same-job overlap and skipped records, disabled jobs, and restart without missed-run replay.
- Tests verify inspectable scheduled records for completed, failed, cancelled, skipped, and clarification-required outcomes when persistence is possible, plus a reported persistence failure.
- Tests verify one specialist per successful request and no external tool or generated-code execution, independently of routing accuracy.
- Failure diagnostics are sanitized and retries terminate within configured bounds.
- Offline tests and live evaluation/demonstration instructions are complete before requesting deployment; fake clients verify mechanics, not live model quality.

**Dependencies:** Phase 5 exit gate.  
**Traceability:** PRD KPI-02, KPI-05, KPI-07, AT-06–10; plan section 10.
