# S01-03: Verify a direct model request

**Story:** As a developer, I want to make a direct live agent/model request after completing the code so I can verify the deployed endpoint, identity, and SDK before final live acceptance.

**Execution phase:** 7. Implement and test direct-request behavior offline in S01-04; this story requires a real authenticated provider response and is not a prerequisite for building orchestration.

**Command:** After deployment and access approval, use `dotnet run --project src/Orchestrator.Poc -- --direct` with specialist settings to verify the provider without routing or a scheduler.

**Acceptance criteria**
- With a configured Azure OpenAI / Microsoft Foundry endpoint and local developer identity, a direct request receives a model response.
- A missing or invalid configuration or provider failure produces a readable, sanitized error without exposing credentials.
- The request uses configured deployment and timeout settings; compatible endpoint and package versions are documented for the demonstration.
- The direct request and response can be demonstrated locally without routing or a scheduler.

**Dependencies:** Phase 6 exit gate, S01-02.

**Traceability:** PRD M7, D-01; plan phase 7.
