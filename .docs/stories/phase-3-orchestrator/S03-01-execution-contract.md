# S03-01: Define shared execution contracts

**Story:** As a developer, I want common request, routing, and result contracts so both entry points can use the same orchestration boundary.

**Acceptance criteria**
- The request carries a unique request ID, source, prompt, session ID, optional job ID, UTC submission time, and cancellation signal.
- A routing decision represents a registered agent ID or no target, a reason, and whether clarification is required.
- Results carry request/source/session identifiers, optional job ID, selected agent and reason when applicable, response or diagnostic, timestamps, elapsed time, optional router/specialist model and token usage, and sanitized error details.
- Result statuses support `Completed`, `ClarificationRequired`, `Failed`, `Cancelled`, and `Skipped`; unavailable provider usage is not invented.

**Dependencies:** Phase 2 exit gate.  
**Traceability:** PRD sections 7 and 9; plan section 4.
