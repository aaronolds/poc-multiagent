# S01-01: Create the local host and configuration

**Story:** As a developer, I want a configurable local host so the POC has a minimal, secure runtime foundation.

**Acceptance criteria**
- A .NET 10 Generic Host and initial test project are created, with dependency injection and configuration appropriate for a local console application.
- Endpoint, deployment/model names, timeouts, retry limits, and output limits are configurable; router and specialist model selections can be configured independently.
- Developer Azure identity is supported for local authentication; credentials are not committed.
- Agent Framework and provider packages are pinned to compatible versions; no HTTP agent-hosting package is required.

**Dependencies:** S00-01.  
**Traceability:** PRD NFR-01–04, NFR-09; plan phases 0–1 and section 8.
