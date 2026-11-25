# S03-02: Route and validate intent

**Story:** As an evaluator, I want each request classified by its primary intent so the orchestrator selects the appropriate specialist or asks for clarification.

**Acceptance criteria**
- The model router uses constrained structured output to classify a prompt and any relevant supplied context as `General`, `Architecture`, `CSharp`, or clarification required.
- Mixed design/code requests select one primary agent: architecture for a design decision and CSharp for implementation emphasis.
- The orchestrator validates the schema and agent ID against the fixed registry before dispatch; unknown IDs never cause a fallback dispatch.
- Malformed structured output is retried at most once; continued failure returns a controlled `Failed` result with no specialist invocation.
- Genuine ambiguity returns `ClarificationRequired` with no specialist invocation; a scheduled request never waits for a person.

**Verification:** Phase 3 uses scripted fake model outputs to verify routing instructions, prompt/context forwarding, schema validation, retries, and controlled outcomes. Correct intent classification by the real model is verified in the Phase 7 live evaluation, not inferred from fake decisions.

**Dependencies:** S03-01.  
**Traceability:** PRD FR-03, FR-05, FR-07; plan section 5.
