# S04-02: Run an interactive conversation

**Story:** As an evaluator, I want to enter prompts in a console and see the selected agent and outcome so I can evaluate the orchestrator.

**Acceptance criteria**
- The console submits prompts through the shared execution contract and orchestrator without requiring the user to name an agent.
- The console displays the selected agent and answer on success, and a readable clarification or sanitized failure otherwise.
- A user can submit clarification as a subsequent turn and start a new or reset session without retaining old history.
- The cross-domain Architecture → CSharp → Architecture scenario can be demonstrated interactively with relevant context retained.

**Dependencies:** S04-01.  
**Traceability:** PRD FR-01, FR-09–10, AT-04; plan phase 4.
