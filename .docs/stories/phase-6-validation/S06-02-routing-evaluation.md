# S06-02: Prepare the routing evaluation

**Story:** As a reviewer, I want a labeled dataset and offline-tested evaluation runner ready before deployment so I can measure live routing accuracy in the final phase.

**Acceptance criteria**
- A versioned dataset contains at least 30 labeled cases covering all three domains, multi-turn follow-ups, mixed-intent cases, and genuinely ambiguous requests with expected clarification.
- An executable evaluation runs the configured router against the dataset, reports expected and actual outcomes and aggregate accuracy, and records the model/configuration used.
- Offline tests use scripted model decisions to verify case execution, expected/actual reporting, aggregate scoring, and failure reporting without Azure access. Ambiguous cases are evaluated against clarification, not forced into an agent.
- Accuracy results do not replace independent tests for single-specialist dispatch, route validation, or session isolation; results are described as a POC measure, not a production reliability claim.
- Document the command and configuration needed to run the same runner against the configured live model during Phase 7.

**Live acceptance:** Phase 7 (S06-04) must achieve at least 90% correct across at least 30 labeled cases with the real router model. Scripted or fake scores do not meet KPI-01.

**Dependencies:** Phase 5 exit gate.  
**Traceability:** PRD KPI-01, AT-01–04; plan section 10.
