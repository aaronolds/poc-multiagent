# S06-01: Correlate logs and traces

**Story:** As a reviewer, I want comparable diagnostics for interactive and scheduled requests so I can understand routing, execution, and failures.

**Acceptance criteria**
- Structured logs and OpenTelemetry spans correlate entry point, router, and specialist using the request ID and include source, status, elapsed time, and job ID for scheduled requests.
- When applicable, diagnostics include selected agent, routing reason, router and specialist durations and model IDs, and sanitized error code.
- Router and specialist input/output token counts are recorded separately only when supplied by the provider; missing counts remain unavailable.
- Automated or inspected examples cover both sources and show that full prompts, answers, and credentials are not logged by default.
- No cost estimates are reported without verified current prices.

**Dependencies:** Phase 5 exit gate.  
**Traceability:** PRD US-07, FR-17–18, FR-20, KPI-06; plan section 9.
