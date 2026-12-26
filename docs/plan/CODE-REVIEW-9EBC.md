# CODE-REVIEW-9EBC — [Medium] Report failed best-effort steps

**Status:** DONE
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-9ebc-report-best-effort`, cut from the run-branch tip.
**Run:** review/2026-12-26-solution-review-fixes

## Objective

An outcome only claims what happened.

## Finding

`EXC-04`, severity **Medium**, in [the review of 2026-12-26](../review/2026-12-26-solution.md), which
gives the full reasoning and the recommended fix. Locations at `be2c381`:

- `src/Enigma.Backup.Core/Archiving/UnixPermissions.cs:51-53`
- `src/Enigma.Backup.Core/Archiving/UnixPermissions.cs:30-34`
- `src/Enigma.Backup.Core/Restoring/RestoreService.cs:459-462`
- `src/Enigma.Backup.Core/Backups/BackupService.cs:337-340`
- `src/Enigma.Backup.Desktop/ViewModels/RunSummary.cs:185`

## Context & constraints

- A mode that cannot be read or applied, a timestamp that cannot be set and a partial archive that
  cannot be deleted are all swallowed.
- `BackupResult` has a `Warnings` list; `RestoreResult` has none. Core has no logger, by design.

## Steps

1. `RestoreResult.Warnings`, filled when a mode or a timestamp could not be applied.
2. A `BackupWarning` when a mode could not be read.
3. A failed cleanup travels with the failure, so the summary says the partial archive is gone only when
   it is.
4. `RunSummary` shows the restore's warnings.
5. Tests for each.

## Acceptance criteria

- Each of the four silent failures reaches the outcome.
- A run with nothing to report reads exactly as before.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- A logger in Core.
- Release notes and the version: 1.6.0 is tagged, so both belong to the next release item.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| One item per finding, or one item with 36 phases | An item per finding | The request asks for a roadmap item per issue | The house default for a review, one item with a phase per finding |
| Does a restore warning change the outcome's kind | No, as for a backup | The two lists mean the same thing | Turning the outcome amber |
