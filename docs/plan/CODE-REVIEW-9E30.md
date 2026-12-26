# CODE-REVIEW-9E30 — [Medium] Destination failure tests

**Status:** DONE
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-9e30-destination-failure-tests`, cut from the run-branch tip.
**Run:** review/2026-12-26-solution-review-fixes

## Objective

Every destination-side failure mode has a test.

## Finding

`TEST-01`, severity **Medium**, in [the review of 2026-12-26](../review/2026-12-26-solution.md), which
gives the full reasoning and the recommended fix. Locations at `be2c381`:

- `src/Enigma.Backup.Core/Restoring/RestoreService.cs:369-375`
- `src/Enigma.Backup.Core/Backups/BackupService.cs:248-253`
- `src/Enigma.Backup.Core/Backups/BackupService.cs:126-133`
- `src/Enigma.Backup.Core/Verification/VerificationService.cs:51`
- `src/Enigma.Backup.Desktop/ViewModels/RunCoordinator.cs:96`

## Context & constraints

- EXC-01, EXC-02, EXC-03 and PERF-01 each bring the test that pins them. This item checks the list and
  adds what is missing.

## Steps

1. Check each failure mode of the finding against the suite.
2. Add `VerifyAsync` cancelled mid-file, and any mode left without a test.

## Acceptance criteria

- The five failure modes of the finding each name a test in the done document.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- Production changes, unless a new test finds a defect.
- Release notes and the version: 1.6.0 is tagged, so both belong to the next release item.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| One item per finding, or one item with 36 phases | An item per finding | The request asks for a roadmap item per issue | The house default for a review, one item with a phase per finding |
| Order | After the four fixes | The tests belong with what they pin | Writing them first, red |
