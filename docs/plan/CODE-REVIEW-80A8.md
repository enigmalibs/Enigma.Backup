# CODE-REVIEW-80A8 — [Low] Split the two 500-line files

**Status:** DONE
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-80a8-split-large-files`, cut from the run-branch tip.
**Run:** review/2026-12-26-solution-review-fixes

## Objective

`InputScanner` and `RestoreService` each do one job.

## Finding

`STYLE-02`, severity **Low**, in [the review of 2026-12-26](../review/2026-12-26-solution.md), which
gives the full reasoning and the recommended fix. Locations at `be2c381`:

- `src/Enigma.Backup.Core/Scanning/InputScanner.cs:1-634`
- `src/Enigma.Backup.Core/Restoring/RestoreService.cs:1-520`

## Context & constraints

- `InputScanner` holds two tree walks; `RestoreService` holds two readers, the conflicts and the
  writing.
- SOLID-01, EXC-01, EXC-04, SEC-02 and ASYNC-03 change both first.

## Steps

1. Move the pattern walk into a class beside `InputScanner`.
2. Move the entry writing (files, conflicts, metadata) out of `RestoreService`.
3. No behaviour change: the existing tests pass unchanged.

## Acceptance criteria

- Both files are under 500 lines.
- No test is edited.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- Public API changes.
- Release notes and the version: 1.6.0 is tagged, so both belong to the next release item.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| One item per finding, or one item with 36 phases | An item per finding | The request asks for a roadmap item per issue | The house default for a review, one item with a phase per finding |
| Visibility of the new classes | Internal | They are parts of the two services | Public, registered services |
