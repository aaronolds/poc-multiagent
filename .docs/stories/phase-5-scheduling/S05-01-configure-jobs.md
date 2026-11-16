# S05-01: Configure recurring predefined jobs

**Story:** As an operator, I want to configure and disable recurring prompts without code changes so scheduled execution remains predictable.

**Acceptance criteria**
- Job configuration supports `JobId`, `Enabled`, exact `Prompt`, `IntervalMinutes`, and `RunOnStartup`, defaulting to false.
- Enabled jobs with valid positive intervals can run while the host is active; disabled jobs do not trigger. Invalid or conflicting job configuration is reported clearly.
- The scheduler submits only the configured prompt; it does not discover or generate work.
- Documentation explains in-process interval scheduling, optional startup execution, and the absence of cron/calendar scheduling or missed-run catch-up.

**Dependencies:** Phase 4 exit gate.  
**Traceability:** PRD US-05, US-09, FR-12–13, FR-15; plan section 7.
