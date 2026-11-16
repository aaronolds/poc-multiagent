# S04-01: Preserve isolated interactive session history

**Story:** As an evaluator, I want relevant prior turns retained within my session so follow-ups can switch specialties without repeating context.

**Acceptance criteria**
- Interactive history is held in memory by session ID; separate sessions do not share turns, and a new or reset session has no previous history.
- Relevant prior turns are supplied to both the router and selected specialist on each interactive request; routing is reevaluated for every turn.
- A completed exchange adds the user turn and response to its session; history is lost on application restart.
- Tests demonstrate an Architecture → CSharp → Architecture conversation retaining necessary design and code context without leaking another session's history.

**Dependencies:** Phase 3 exit gate.  
**Traceability:** PRD US-04, FR-04, FR-10, KPI-03; plan section 6.
