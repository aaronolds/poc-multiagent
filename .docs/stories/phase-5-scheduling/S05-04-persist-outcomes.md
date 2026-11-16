# S05-04: Persist scheduled outcomes locally

**Story:** As an operator, I want an inspectable record for each scheduled occurrence so I can review its answer or why it did not complete.

**Acceptance criteria**
- Each scheduled outcome is written as one machine-readable record under `output/scheduled/`, keyed by job and request IDs, including status, timestamps, agent when selected, and the complete answer or controlled diagnostic.
- Completed, failed, cancelled, skipped, and clarification-required outcomes are saved when feasible, including outcomes without a specialist call.
- The output directory is excluded from source control; full prompt and answer bodies are not emitted to telemetry by default.
- Persistence failures are reported in sanitized diagnostics without falsely claiming a record was saved; shutdown recording is best effort.
- A configured interval run can be inspected on disk; console notifications, if shown, do not interleave long scheduled answers with an interactive conversation.

**Dependencies:** S05-01, S03-01.  
**Traceability:** PRD US-06, FR-16–17, NFR-08; plan section 7.
