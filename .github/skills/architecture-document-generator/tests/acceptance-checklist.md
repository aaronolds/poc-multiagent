# Acceptance Checklist

Use this checklist to review output produced by the skill.

## Completeness

- The document follows the requested template structure.
- All major input requirements appear somewhere in the architecture.
- Security, deployment, and operations are covered.
- Risks, tradeoffs, and open questions are included.
- Testing Strategy section (§12) is present for systems with defined quality expectations, or noted as omitted with justification.
- Accessibility section (§8) is present for systems with user-facing interfaces, or noted as omitted with justification.
- Performance Budget section (§10) is present for systems with latency-sensitive interactions or performance SLAs, or noted as omitted with justification.
- Omitted sections are listed at the top of the document per the section-relevance rule.

## Correctness

- Confirmed facts are not mixed with assumptions.
- No scale, compliance, or vendor claims were invented.
- No fabricated SLAs, latency numbers, throughput figures, compliance certifications, or vendor-specific features appear unless the user explicitly provided them.
- The deployment description matches the proposed system structure.
- Data flows are consistent with interfaces and storage choices.

## Usability

- The document is specific enough for engineering review.
- Open questions are concrete and decision-relevant.
- The language is concise and technical.
- The architecture is actionable, not generic.

## Quality Gates

- Every `TBD` has a corresponding item in `Open Questions`.
- Major technical decisions include rationale or tradeoffs.
- Operational concerns are not an afterthought.
- Terminology is consistent across the document.
- Every non-functional requirement in §3.2 is addressed by at least one design decision, deployment choice, or operational concern elsewhere in the document. Unaddressed NFRs appear in Open Questions.
- Performance Budget targets (when present) are traceable to NFRs in §3.2 or user-supplied inputs.
- Accessibility compliance targets (when present) name a specific standard and level (e.g., WCAG 2.1 AA).
- Testing Strategy (when present) covers at least unit, integration, and one form of non-functional testing relevant to the system.

## ADR Quality (when ADRs are generated)

### Structure and Format

- ADR number is sequential and follows `ADR-NNNN-[slug].md` naming convention.
- File is placed in `/Docs/adr/`.
- Header includes Status, Date, Decision Makers, and Related Work Items.
- Status uses a valid value (Proposed, Accepted, In Progress, Complete, Superseded, Rejected).
- All 10 core sections are present and contain meaningful content.

### Content Quality

- Context clearly explains the problem and current state.
- Decision drivers are specific and measurable.
- At least 3 options are evaluated with pros, cons, estimated effort, and recommendation.
- Decision outcome clearly states chosen option with rationale.
- Rejection reasons are provided for each non-chosen option.
- At least 3 positive consequences are documented.
- At least 3 negative consequences are documented with mitigation strategies.
- Success metrics are specific and measurable.
- Risk table includes probability, impact, and mitigation strategy for each risk.

### Separation of Concerns

- No implementation code or scripts appear in the ADR.
- No step-by-step checklists or procedures appear in the ADR.
- No detailed configuration examples (YAML, JSON, etc.) appear in the ADR.
- Implementation guide reference is included when technical details are needed.
- Focus is on "why" (the decision), not "how" (the implementation).

### Relationships and References

- Related work items are linked.
- Related ADRs are referenced in the "Related Decisions" section.
- "Depends On" and "Influences" sections are populated when applicable.
- External documentation is linked where relevant.
