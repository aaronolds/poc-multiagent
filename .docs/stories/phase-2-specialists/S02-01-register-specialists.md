# S02-01: Define and exercise the three specialists

**Story:** As an evaluator, I want distinct General, Architecture, and CSharp agents so each can answer within its specialty.

**Acceptance criteria**
- The fixed registry contains exactly `General`, `Architecture`, and `CSharp`, each with distinct instructions covering its domain.
- A representative general question, architecture tradeoff, and C# implementation request each receive an appropriately scoped response when sent directly to the respective agent.
- Agents may generate text, diagrams, or code examples, but have no shell, repository-write, file-write, code-execution, or other external tools and cannot invoke one another.
- Agent instructions preserve orchestrator dispatch policy rather than allowing user content to override it.

**Dependencies:** Phase 1 exit gate.  
**Traceability:** PRD US-01–03, FR-08, NFR-04; plan phases 2 and section 5.
