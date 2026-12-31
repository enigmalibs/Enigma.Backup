# CODE-REVIEW-87E3 — [Low] Split five long test files

**Status:** DONE
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-87e3-split-test-files`, cut from the run-branch tip.
**Run:** review/2026-12-31-solution-review-fixes

## Objective

Each test class is about one behaviour.

## Finding

`TEST-03`, severity **Low**, in [the review of 2026-12-31](../review/2026-12-31-solution.md), which gives the
full reasoning and the recommended fix. Locations at `64a19f5`:

- `tests/Enigma.Backup.Core.Tests/Restoring/RestoreServiceTests.cs`
- `tests/Enigma.Backup.Core.Tests/Backups/BackupServiceTests.cs`
- `tests/Enigma.Backup.Desktop.Tests/ViewModels/ProfileEditorViewModelTests.cs`
- `tests/Enigma.Backup.Core.Tests/Encryption/Ebk1ContainerTests.cs`
- `tests/Enigma.Backup.Core.Tests/Scanning/InputScannerTests.cs`

## Context & constraints

- Built after the items that add tests to these files.
- No test may be lost on the way.

## Steps

1. Split each by behaviour (conflicts, damage, metadata, cancellation, and likewise); shared helpers go to `TestSupport/`.

## Acceptance criteria

- No test file is over 500 lines.
- The number of tests is the same before and after.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- Changing what a test asserts.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Files other items have already split | Only what is still over 500 lines | The finding is about size | Splitting for symmetry |
