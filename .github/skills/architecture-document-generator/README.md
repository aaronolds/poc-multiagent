# Architecture Document Generator Skill Package

This package provides a production-ready skill for generating software architecture documents with a separate reusable template.

## Package Contents

- `skill.md`: skill definition, behavior, and workflow
- `instructions.md`: execution guidance for the model
- `examples.md`: representative input/output patterns
- `templates/architecture-doc-template.md`: default architecture document template
- `templates/adr-template.md`: full Nygard-format architecture decision record template (10 sections)
- `tests/acceptance-checklist.md`: review checklist for output quality (includes ADR-specific gates)

## Recommended Usage

Use this skill when the user wants a software architecture document drafted from requirements, notes, or a PRD.

## Design Approach

The package separates:

- skill behavior and guardrails
- detailed model instructions
- reusable document templates
- example invocations and acceptance checks

## Integration Notes

If your skill runner supports a default template path, point it to:
`templates/architecture-doc-template.md`

If the user supplies a custom template, that template should override the default structure.

## Expected Output

A Markdown architecture document that:

- follows the chosen template
- states assumptions explicitly
- includes risks, tradeoffs, and open questions
- covers design, deployment, security, and operations

## ADR Support

The ADR template follows Michael Nygard's standard format with 10 core sections: context, decision drivers, considered options, decision outcome, consequences, success metrics, risks, detailed alternatives, related decisions, and references. ADRs document **decisions and rationale** only — implementation details belong in separate guides.

For ADR-heavy workflows requiring ADO integration (wiki publishing, work item linking), use the `@ADR-Generator` agent instead of this skill.
