# CODE-REVIEW-A1C6 — [High] Skip or retry a failed entry

**Branch:** `review/code-review-a1c6-restore-entry-errors`
**Run:** review/2026-12-31-solution-review-fixes

## Summary

A file or folder the destination does not take is now a question, Skip, Retry or Abort, with "apply to all",
where it used to end the restore. Skip costs that entry and lists it with its reason; Abort keeps what has been
restored, as it does for a conflict. Retry goes on from the last block that was written: the archive can only be
read once, so the block that failed is still in memory and is written again at the same place in the file.
What fails in the archive itself still ends the restore.

## Files/modules touched

- Created:
  - `docs/done/CODE-REVIEW-A1C6.md`
  - `tests/Enigma.Backup.Core.Tests/Restoring/RestoreErrorTests.cs`
  - `tests/Enigma.Backup.Core.Tests/TestSupport/Archives.cs`
- Modified:
  - `docs/plan/CODE-REVIEW-A1C6.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Core/Errors/BackupErrorAction.cs`
  - `src/Enigma.Backup.Core/Errors/BackupErrorKind.cs`
  - `src/Enigma.Backup.Core/Restoring/EntryRestorer.cs`
  - `src/Enigma.Backup.Core/Restoring/IRestoreService.cs`
  - `src/Enigma.Backup.Core/Restoring/RestoreOutcome.cs`
  - `src/Enigma.Backup.Core/Restoring/RestoreResult.cs`
  - `src/Enigma.Backup.Core/Restoring/RestoreService.cs`
  - `src/Enigma.Backup.Core/Restoring/RestoreState.cs`
  - `src/Enigma.Backup.Desktop/Services/DialogService.cs`
  - `src/Enigma.Backup.Desktop/Services/IDialogService.cs`
  - `src/Enigma.Backup.Desktop/ViewModels/ErrorDecisionDialogViewModel.cs`
  - `src/Enigma.Backup.Desktop/ViewModels/VerifyRestorePageViewModel.cs`
  - `tests/Enigma.Backup.Core.Tests/Archiving/RoundTripTests.cs`
  - `tests/Enigma.Backup.Core.Tests/Archiving/ZipFormatTests.cs`
  - `tests/Enigma.Backup.Core.Tests/Encryption/Ebk1ContainerTests.cs`
  - `tests/Enigma.Backup.Core.Tests/Encryption/EncryptedRoundTripTests.cs`
  - `tests/Enigma.Backup.Core.Tests/Encryption/GoldenArchiveCompatibilityTests.cs`
  - `tests/Enigma.Backup.Core.Tests/Restoring/RestoreServiceTests.cs`
  - `tests/Enigma.Backup.Core.Tests/TestSupport/OpenFile.cs`
  - `tests/Enigma.Backup.Desktop.Tests/TestSupport/FakeRunServices.cs`
  - `tests/Enigma.Backup.Desktop.Tests/ViewModels/DecisionDialogViewModelTests.cs`
  - `tests/Enigma.Backup.Desktop.Tests/ViewModels/VerifyRestorePageViewModelTests.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Types of the question | The backup's: `IBackupErrorHandler`, `BackupErrorDecision`, `ErrorDecisionPolicy`, with a new `BackupErrorKind.WriteFailed` | They live in `Errors`, speak of "a run", and already hold every rule the restore needs (sticky answers, no sticky Retry). A second set would have been the same five types again |
| How a file is written | Whole blocks at explicit offsets, without `FileStream`'s buffer | A buffered write can fail when the file is closed, when nobody can be asked any more |
| An unfinished file that cannot be deleted after a Skip | Listed among what was left out | No exception carries it any more |

## Deviations & follow-ups

- The plan had types of its own for the restore; see the first decision.
- A folder that was skipped is asked about again for each file in it, unless "apply to all" is ticked: each file
  tries to create the folder it needs.

## Build/test evidence

- Baseline of the run: see [CODE-REVIEW-795F](CODE-REVIEW-795F.md).
- Debug and Release with 0 warnings, 0 errors; **789 total, 789 passed, 0 failed, 0 skipped**.
- 14 test cases added: a file where a folder has to be (Skip, Retry, Abort), a locked folder with apply to all, a
  disk that fills up mid-file (Retry gives the identical file; Skip restores the next one), a leftover, a
  damaged archive that is never asked about, the dialog's words, and the page's wiring.
- `RestoreAsync_WhenTheDiskFillsUp…` now expects the question instead of an exception.
- Fix budget: 0 cycles used.

## Documentation sweep

- Nothing described the old behaviour. The new question is for the README and the QA checklist of the release item.
