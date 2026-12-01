# S06-04: Demonstrate POC exit gates

**Story:** As a stakeholder, I want a reproducible end-to-end demonstration so I can verify that the POC delivers its agreed capabilities.

**Execution phase:** 7. Prepare the demonstration instructions during Phase 6; execute and record the live demonstration only after code readiness, deployment, and direct live verification.

**Acceptance criteria**
- Document prerequisites and commands for configuring the endpoint and local identity, starting the host, running the routing evaluation and tests, and inspecting scheduled output and diagnostics without committing secrets.
- Demonstrate a general question, an architecture design request, and a C# implementation follow-up; continue with an architecture review and verify the Architecture → CSharp → Architecture context transition.
- Enable a short-interval predefined C# prompt and show an unattended run, saved result, fresh session, and no unrelated interactive history.
- Show comparable diagnostics for both sources, including request ID, status, selected agent when applicable, timing, scheduled job ID, and provider-reported usage when available.
- Run the S06-02 evaluation against the configured live router model and achieve at least 90% correct across at least 30 labeled cases; offline/fake results do not count toward this target.
- Record the evaluation score, test outcomes, and demonstration evidence against all PRD P0 stories and plan acceptance gates; unresolved failures prevent the phase exit.

**Dependencies:** Phase 6 exit gate, S01-02, S01-03.

**Prepared instructions:** The root [README demonstration checklist](../../../README.md#phase-7-demonstration-checklist-prepared-not-yet-executed) provides the configuration, direct request, independent tests, `--evaluate-routing`, cross-specialist conversation, short-interval/unattended scheduling, and diagnostics/output inspection commands. These instructions were prepared offline in Phase 6; this story remains pending live execution and evidence.

**Traceability:** PRD M7, KPI-01–08, and acceptance scenarios; plan phase 7 and sections 10, 12, and 14.
