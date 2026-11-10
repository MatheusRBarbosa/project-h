# Specs

One file per feature: `NNN-short-slug.md`, numbered in order (`001-…`, `002-…`). The spec is the handoff between agents: the context-agent writes it, the qa-agent turns it into tests, the game-agent implements it.

## Status lifecycle

| Status | Meaning | Set by |
|---|---|---|
| `DRAFT` | Open questions remain | context-agent |
| `READY` | No open questions; safe to write tests | context-agent |
| `RED` | Failing tests exist for every acceptance criterion | qa-agent |
| `GREEN` | Implementation done, tests pass | game-agent |
| `VERIFIED` | Full suite and Godot build pass, every criterion covered | qa-agent |

## Template

```markdown
# NNN — Title

Status: DRAFT

## Request
The user's words, verbatim.

## Goal
One or two sentences: what the player can do or see after this that they could not before.

## In scope
- …

## Out of scope
- Things a reader might assume are included but are not.

## Acceptance criteria
Each one observable and testable, phrased as given / when / then where it helps.
- AC-1: …
- AC-2: …

## Contract
Public types and members in `core/` that tests will call. Names and signatures only.

## Assets needed
3D models for the blender-agent, or "None".

## Open questions
Must be empty before the status becomes READY.

## Decisions
Answers the user gave while this spec was written, with the decision-log id if one was added.
```
