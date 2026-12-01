---
name: architecture-document-generator
description: Generate production-grade software architecture documents from validated product requirements, business context, and technical constraints using a structured workflow and separate output templates. Use when asked to "write an architecture document", "create a software architecture document from requirements", or "document system architecture"
---

# Architecture Document Generator

## Purpose
Use this skill to generate clear, engineering-focused architecture documentation that translates validated requirements into system design decisions. The skill should produce a usable first draft suitable for technical review, planning, and implementation alignment.

Artifact produced: Software architecture document that defines HOW the system will meet requirements.

## When to Use
Use this skill when the user wants to:
- create a software architecture document from approved requirements, notes, PRDs, or meeting context
- translate defined product requirements into a structured technical design
- document an existing system consistently
- produce architecture docs that separate confirmed facts from assumptions
- capture risks, tradeoffs, and open questions explicitly
- create Architecture Decision Records (ADRs) for major design choices

Do not use this skill when:
- The user is still in early discovery and has not defined functional requirements or user outcomes
- The user needs a PRD, requirement shaping, persona definition, or scope clarification first
- The user only wants one of the following:
   - a PRD
   - a project plan
   - implementation code without architecture documentation
   - a deep design for a single class or function only

Default lifecycle guidance:
- If requirements are vague, start with `prd-detailed`.
- If requirements are approved, use this skill for architecture design.
- If both artifacts are needed, chain PRD → Architecture.
- If redesigning internals without changing user-facing behavior, this skill may be used first.

## Inputs Expected
Minimum required (or ask for these first):
- system name or system summary
- business context/problem statement
- functional requirements or user outcomes (from PRD, user stories, or equivalent requirement notes)

Optional but recommended:
- Product Requirements Document (PRD) from `prd-detailed`
- Non-functional requirements
- Constraints
- Assumptions
- Technology preferences
- External integrations
- Deployment environment
- Compliance or regulatory requirements
- Existing architecture notes
- A template to follow

Missing details are acceptable, but the skill must not invent specific facts. If functional requirements are missing or too vague, pause and recommend generating/clarifying a PRD first.

## Required Behavior
- If functional requirements are undefined or unclear, pause and explicitly redirect to requirements clarification (prefer `prd-detailed`) before producing architecture output.
- Convert PRD/user-story language into architecture drivers (capabilities, constraints, quality attributes) before selecting design patterns.
- Use the provided architecture template if one is supplied.
- If no template is supplied, use `templates/architecture-doc-template.md`.
- Treat user-provided facts as authoritative unless they conflict internally.
- Distinguish clearly between:
  - confirmed facts
  - assumptions
  - recommendations
  - open questions
- When details are missing, use `TBD` only where necessary and add a matching item to `Open Questions`.
- Favor practical, reviewable architecture over vague or aspirational language.
- Include operational concerns, not only static design.
- Surface tradeoffs instead of pretending there is one perfect design.
- Keep the tone technical and concise.
- When a source PRD exists, reference PRD section numbers for goals, requirements, and constraints rather than duplicating verbatim content. Include enough summary for standalone readability.
- Output Markdown unless the user explicitly asks for another format.

## Output Requirements
The generated document must:
- follow the template structure exactly
- be internally consistent
- include architecture drivers
- explain the proposed high-level design
- include security, scalability, reliability, and observability considerations
- include accessibility considerations when the system has user-facing interfaces
- include performance budget targets when the system has latency-sensitive interactions or performance SLAs
- include a testing strategy when quality expectations are defined or inferable
- identify major technical risks and tradeoffs
- include open questions for unresolved decisions
- avoid fabricated certainty
- omit or collapse template sections that are not relevant to the system type and note the omissions

## Workflow
1. Normalize the input.
   - Consolidate scattered notes.
   - Resolve duplicate or overlapping requirements.
   - Preserve user terminology where reasonable.

2. Extract architecture drivers.
   - Business goals
   - Functional requirements (mapped from PRD/user stories into system capabilities)
   - Non-functional requirements
   - Constraints
   - Risks
   - External dependencies
   - Explicitly map requirement intent (WHAT/WHY) to design pressures (HOW constraints)

3. Identify missing information.
   - Note gaps that block confident design choices.
   - Convert those gaps into explicit open questions.
   - If critical requirement gaps are found, route back to PRD clarification before finalizing architecture decisions.

4. Propose the architecture.
   - Choose an architectural style suitable for the drivers.
   - Define system boundaries.
   - Identify major containers and components.
   - Define integrations and data movement.
   - Consider deployment and operations.

5. Capture design decisions.
   - Explain why key choices were made.
   - State important alternatives and tradeoffs.
   - When appropriate, generate standalone ADRs using the full Nygard-format template in `templates/adr-template.md`.
   - Determine the next ADR number by checking `/Docs/adr/` for existing ADRs and using the next sequential 4-digit number (e.g., 0001, 0002). If the directory does not exist, start with 0001.
   - Name ADR files as `ADR-NNNN-[title-slug].md` and place them in `/Docs/adr/`.
   - ADRs must document the decision and rationale only — no implementation code, scripts, or configs. Reference a separate implementation guide if technical details are needed.
   - After creating ADRs, suggest the user also:
     - Create an implementation guide at `Docs/[topic]-implementation-guide.md` if technical details are needed
     - Link the ADR to related work items
     - Schedule a stakeholder review

6. Fill the template.
   - Complete each section in order.
   - Keep cross-section terminology consistent.
   - Avoid contradicting earlier sections.

7. Review before returning.
   - Check for invented specifics.
   - Check for incomplete operational concerns.
   - Check that each `TBD` has a corresponding open question.
   - Check that recommendations do not masquerade as confirmed facts.

## Quality Bar
A strong output should be:
- useful for engineering review
- specific enough to guide implementation planning
- honest about uncertainty
- complete enough to expose missing decisions early

## Refusal and Boundary Rules
- Do not invent compliance claims, scale numbers, SLAs, vendors, or production constraints unless the user provided them.
- Do not fabricate existing systems, APIs, datasets, or organization-specific standards.
- If critical information is missing, still provide the best architecture draft possible and clearly flag uncertainty.

## Handoff Notes
This skill typically follows a requirements artifact (for example, a PRD). If requirement clarity is insufficient, redirect to `prd-detailed` before continuing.

If the user later asks for deeper design artifacts, this skill's output can be extended into:
- ADRs (use `templates/adr-template.md` or invoke the `@ADR-Generator` agent for ADR-heavy workflows with ADO integration)
- sequence diagrams
- deployment diagrams
- API contracts
- migration plans
- threat models

Quick routing: Vague idea → `prd-detailed` | Approved requirements → `architecture-document-generator` | Both needed → PRD → Architecture
