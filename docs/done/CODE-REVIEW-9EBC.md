# CODE-REVIEW-9EBC — [Medium] Report failed best-effort steps

**Branch:** `review/code-review-9ebc-report-best-effort`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

Four steps could fail without a word. A Unix mode that cannot be read is now a `BackupWarning`. A date or
a mode the destination refuses is a `RestoreWarning` on the new `RestoreResult.Warnings`, shown in the
outcome. When the unfinished file cannot be deleted, the exception that ends the run carries its path in
`LeftoverFile`; the outcome then names the file instead of saying the partial archive is gone.

## Files/modules touched

- Created:
  - `src/Enigma.Backup.Core/Errors/LeftoverFileExtensions.cs`
  - `src/Enigma.Backup.Core/Restoring/RestoreWarning.cs`
  - `src/Enigma.Backup.Core/Restoring/RestoreWarningKind.cs`
  - `docs/done/CODE-REVIEW-9EBC.md`
- Modified:
  - `README.md`
  - `docs/plan/CODE-REVIEW-9EBC.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Core/Archiving/TarEntryWriter.cs`
  - `src/Enigma.Backup.Core/Archiving/UnixPermissions.cs`
  - `src/Enigma.Backup.Core/Backups/BackupService.cs`
  - `src/Enigma.Backup.Core/Backups/BackupWarningKind.cs`
  - `src/Enigma.Backup.Core/Backups/IBackupService.cs`
  - `src/Enigma.Backup.Core/Restoring/IRestoreService.cs`
  - `src/Enigma.Backup.Core/Restoring/RestoreResult.cs`
  - `src/Enigma.Backup.Core/Restoring/RestoreService.cs`
  - `src/Enigma.Backup.Desktop/ViewModels/RunCoordinator.cs`
  - `src/Enigma.Backup.Desktop/ViewModels/RunSummary.cs`
  - `tests/Enigma.Backup.Core.Tests/Backups/BackupServiceTests.cs`
  - `tests/Enigma.Backup.Core.Tests/Restoring/RestoreServiceTests.cs`
  - `tests/Enigma.Backup.Core.Tests/TestSupport/AccessDenial.cs`
  - `tests/Enigma.Backup.Desktop.Tests/TestSupport/Results.cs`
  - `tests/Enigma.Backup.Desktop.Tests/ViewModels/RunCoordinatorTests.cs`
  - `tests/Enigma.Backup.Desktop.Tests/ViewModels/RunSummaryTests.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| How the leftover travels | An extension property over `Exception.Data` | It has to work for a cancellation, an abort and a failure alike, without changing which exception is thrown |
| One restore warning per file, or one per problem | One per problem, with a count and the first path | A FAT drive refuses the mode of every file; 60,000 equal lines would hide the rest |
| A file's date that is refused | A warning, as for a folder | It ended the whole restore before |
| The unfinished file of a restore | Reported in the same way | EXC-01 introduced that file, with the same silent cleanup |

## Deviations & follow-ups

- No test makes the destination refuse a date: Linux has no such refusal for one's own files. The mode's
  refusal, in the same method, is tested.

## Build/test evidence

- Baseline: the run's, in [CODE-REVIEW-B8A6](CODE-REVIEW-B8A6.md): 591 passed, 0 failed, 0 skipped; 0 warnings.
- After the change: Debug and Release builds with **0 warnings, 0 errors**; the whole suite **632 total, 632 passed, 0 failed, 0 skipped** (Core 287, Desktop 345; both test projects, run side by side).
- 9 test cases added: an archive that cannot be deleted after a cancellation and on a full disk, the
  unfinished file of a restore, a folder whose mode cannot be read, a mode refused twice and reported
  once, no warnings on an ordinary restore, and the outcome for each of the three endings.
- Fix budget: 0 cycles used.

## Documentation sweep

- `README.md`: the sentence on the partial archive says what happens when it cannot be deleted.
