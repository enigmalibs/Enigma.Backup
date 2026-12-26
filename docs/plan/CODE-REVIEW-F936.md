# CODE-REVIEW-F936 — [Low] Remove unexplained ! operators

**Status:** DONE
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-f936-null-forgiving`, cut from the run-branch tip.
**Run:** review/2026-12-26-solution-review-fixes

## Objective

The compiler sees the checks that make four values non-null.

## Finding

`STYLE-03`, severity **Low**, in [the review of 2026-12-26](../review/2026-12-26-solution.md), which
gives the full reasoning and the recommended fix. Locations at `be2c381`:

- `src/Enigma.Backup.Core/Backups/BackupService.cs:182`
- `src/Enigma.Backup.Core/Profiles/ProfileName.cs:42`
- `src/Enigma.Backup.Desktop/Services/UnhandledErrorBatch.cs:85`
- `src/Enigma.Backup.Desktop/ViewModels/ProfileEditorViewModel.cs:278`

## Context & constraints

- Four `!` rest on a check a few lines away.

## Steps

1. `[NotNullWhen(true)]` on `ProfileName.IsValid`; patterns in `UnhandledErrorBatch` and
   `ProfileEditorViewModel`; a non-null local in `BackupService`.

## Acceptance criteria

- No `!` null-forgiving operator remains at the four locations, and nothing is suppressed instead.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- Test code.
- Release notes and the version: 1.6.0 is tagged, so both belong to the next release item.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| One item per finding, or one item with 36 phases | An item per finding | The request asks for a roadmap item per issue | The house default for a review, one item with a phase per finding |
| If an earlier item moved the code | Follow it | The finding is about the operator, not the line | Skipping it |
