# CODE-REVIEW-2AC8 — [Low] One path-comparison rule

**Status:** DONE
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-2ac8-path-comparison`, cut from the run-branch tip.
**Run:** review/2026-12-26-solution-review-fixes

## Objective

Whether two paths are the same is decided in one place.

## Finding

`SOLID-04`, severity **Low**, in [the review of 2026-12-26](../review/2026-12-26-solution.md), which
gives the full reasoning and the recommended fix. Locations at `be2c381`:

- `src/Enigma.Backup.Core/Scanning/PathUtilities.cs:18-19`
- `src/Enigma.Backup.Core/Profiles/ProfileStore.cs:201-202`
- `src/Enigma.Backup.Desktop/ViewModels/ProfileEditorViewModel.cs:359-360`

## Context & constraints

- `PathUtilities.Comparison`, `ProfileStore` and `ProfileEditorViewModel` each define it.

## Steps

1. Make the rule reachable from the Desktop and use it at the three places; delete the two copies.

## Acceptance criteria

- One definition remains in `src/`.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- The comparison itself, which does not change.
- Release notes and the version: 1.6.0 is tagged, so both belong to the next release item.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| One item per finding, or one item with 36 phases | An item per finding | The request asks for a roadmap item per issue | The house default for a review, one item with a phase per finding |
| Exposure | Make only the rule public | The other members are details of the scan | `InternalsVisibleTo` |
