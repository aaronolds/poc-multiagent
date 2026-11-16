# S06-04: Demonstrate POC exit gates

**Story:** As a stakeholder, I want a reproducible end-to-end demonstration so I can verify that the POC delivers its agreed capabilities.

**Acceptance criteria**
- Document prerequisites and commands for configuring the endpoint and local identity, starting the host, running the routing evaluation and tests, and inspecting scheduled output and diagnostics without committing secrets.
- Demonstrate a general question, an architecture design request, and a C# implementation follow-up; continue with an architecture review and verify the Architecture → CSharp → Architecture context transition.
- Enable a short-interval predefined C# prompt and show an unattended run, saved result, fresh session, and no unrelated interactive history.
- Show comparable diagnostics for both sources, including request ID, status, selected agent when applicable, timing, scheduled job ID, and provider-reported usage when available.
- Record the evaluation score, test outcomes, and demonstration evidence against all PRD P0 stories and plan acceptance gates; unresolved failures prevent the phase exit.

**Dependencies:** S06-01, S06-02, S06-03.  
**Traceability:** PRD M6 and acceptance scenarios; plan sections 10, 12, and 14.
