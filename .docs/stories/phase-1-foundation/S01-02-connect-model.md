# S01-02: Verify a direct model request

**Story:** As a developer, I want to make a direct agent/model request so I can verify the configured endpoint and SDK before building orchestration.

**Acceptance criteria**
- With a configured Azure OpenAI / Microsoft Foundry endpoint and local developer identity, a direct request receives a model response.
- A missing or invalid configuration or provider failure produces a readable, sanitized error without exposing credentials.
- The request uses configured deployment and timeout settings; compatible endpoint and package versions are documented for the demonstration.
- The direct request and response can be demonstrated locally without routing or a scheduler.

**Dependencies:** S01-01; access to a compatible endpoint and deployment.  
**Traceability:** PRD M1, D-01; plan phase 1.
