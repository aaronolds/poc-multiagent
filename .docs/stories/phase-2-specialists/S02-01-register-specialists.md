# S02-01: Define and exercise the three specialists

**Story:** As an evaluator, I want distinct General, Architecture, and CSharp agents so each can answer within its specialty.

**Acceptance criteria**
- The fixed registry contains exactly `General`, `Architecture`, and `CSharp`, each with distinct instructions covering its domain.
- Offline representative general, architecture, and C# requests verify that each agent supplies its distinct instructions, forwards the prompt, and returns the scripted model response.
- Agents may generate text, diagrams, or code examples, but have no shell, repository-write, file-write, code-execution, or other external tools and cannot invoke one another.
- Agent instructions preserve orchestrator dispatch policy rather than allowing user content to override it.

**Live acceptance:** Verify appropriately scoped answers from all three specialists with the configured live model in Phase 7 (S06-04); canned responses do not demonstrate answer quality.

**Dependencies:** Phase 1 exit gate.  
**Traceability:** PRD US-01–03, FR-08, NFR-04; plan phases 2 and section 5.
