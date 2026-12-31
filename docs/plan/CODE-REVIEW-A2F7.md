# CODE-REVIEW-A2F7 — [Low] Test project names

> Abandoned when planned: the finding itself recommends no change.

**Status:** ABANDONED
**Type:** CODE-REVIEW (single-phase)
**Branch:** none
**Run:** review/2026-12-31-solution-review-fixes

## Objective

None: the finding asks for no change.

## Finding

`TEST-04`, severity **Low**, in [the review of 2026-12-31](../review/2026-12-31-solution.md), which gives the
full reasoning and the recommended fix. Locations at `64a19f5`:

- `tests/Enigma.Backup.Core.Tests/Enigma.Backup.Core.Tests.csproj:1`
- `tests/Enigma.Backup.Desktop.Tests/Enigma.Backup.Desktop.Tests.csproj:1`

## Context & constraints

- `CLAUDE.md` records the bare `.Tests` as this repository's name on purpose and forbids the rename (CODE-REVIEW-1FF5).

## Steps

1. None.

## Acceptance criteria

- The row and its footnote say why nothing was done.

## Out of scope

- Renaming the projects.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| A row for a finding that is dropped | Yes, `ABANDONED` | The request is a roadmap item per finding, and the reason should be findable | Leaving it out |
