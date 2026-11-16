# S06-02: Evaluate routing accuracy

**Story:** As a reviewer, I want a labeled, repeatable routing evaluation so I can assess whether the POC meets its routing target.

**Acceptance criteria**
- A versioned dataset contains at least 30 labeled cases covering all three domains, multi-turn follow-ups, mixed-intent cases, and genuinely ambiguous requests with expected clarification.
- An executable evaluation runs the configured router against the dataset, reports expected and actual outcomes and aggregate accuracy, and records the model/configuration used.
- At least 90% of cases match their agreed labels; ambiguous cases are evaluated against clarification, not forced into an agent.
- Accuracy results do not replace independent tests for single-specialist dispatch, route validation, or session isolation; results are described as a POC measure, not a production reliability claim.

**Dependencies:** Phase 5 exit gate.  
**Traceability:** PRD KPI-01, AT-01–04; plan section 10.
