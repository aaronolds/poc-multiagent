# S01-04: Implement and verify model requests offline

**Story:** As a developer, I want deterministic model test support so I can complete the application before deploying Azure resources.

**Acceptance criteria**
- Direct-request code supports the configured Azure OpenAI and Foundry providers, with a replaceable model/agent boundary for deterministic fake clients in tests.
- Offline tests require no deployed endpoint, Azure login, or credentials and exercise the same request path used by the real providers.
- Tests verify prompt forwarding and configured request limits, successful response handling, invalid configuration, and bounded/sanitized timeout and provider-failure outcomes.
- Fake clients can supply scripted routing decisions and responses, capture instructions/context, and simulate failures for later implementation phases; they are test support, not a replacement production provider.
- Parameterized Bicep templates and setup instructions are prepared; Bicep build, lint, and example-parameter validation pass without creating Azure resources.
- Document offline test commands and clearly separate offline results from the live authentication, SDK compatibility, answer-quality, and routing checks deferred to Phase 7.

**Dependencies:** S01-01.
**Traceability:** PRD M1, NFR-03-04, NFR-07, NFR-09-10, INF-03; plan phases 1 and 7 and section 10.
