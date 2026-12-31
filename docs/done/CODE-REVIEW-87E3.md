# CODE-REVIEW-87E3 — [Low] Split five long test files

**Branch:** `review/code-review-87e3-split-test-files`
**Run:** review/2026-12-31-solution-review-fixes

## Summary

Four test files were still over 500 lines and mixed several behaviours each. They are now thirteen, one behaviour
each and none over 300 lines. The helpers that more than one of them needs moved to `TestSupport/`.
`ProfileEditorViewModelTests`, the fifth file of the finding, was already split by CODE-REVIEW-083E.

## Files/modules touched

- Created:
  - `docs/done/CODE-REVIEW-87E3.md`
  - `tests/Enigma.Backup.Core.Tests/Backups/ArchiveNameTests.cs`
  - `tests/Enigma.Backup.Core.Tests/Backups/BackupErrorTests.cs`
  - `tests/Enigma.Backup.Core.Tests/Backups/StoppedBackupTests.cs`
  - `tests/Enigma.Backup.Core.Tests/Encryption/ArchivePasswordTests.cs`
  - `tests/Enigma.Backup.Core.Tests/Encryption/Ebk1TamperingTests.cs`
  - `tests/Enigma.Backup.Core.Tests/Restoring/DamagedArchiveRestoreTests.cs`
  - `tests/Enigma.Backup.Core.Tests/Restoring/RestoreConflictTests.cs`
  - `tests/Enigma.Backup.Core.Tests/Restoring/RestoreMetadataTests.cs`
  - `tests/Enigma.Backup.Core.Tests/Restoring/UnfinishedRestoreTests.cs`
  - `tests/Enigma.Backup.Core.Tests/Scanning/InputScannerErrorTests.cs`
  - `tests/Enigma.Backup.Core.Tests/Scanning/InputScannerExclusionTests.cs`
  - `tests/Enigma.Backup.Core.Tests/TestSupport/BackupRun.cs`
  - `tests/Enigma.Backup.Core.Tests/TestSupport/EncryptedArchives.cs`
  - `tests/Enigma.Backup.Core.Tests/TestSupport/Scans.cs`
- Modified:
  - `docs/plan/CODE-REVIEW-87E3.md`
  - `docs/roadmap.md`
  - `tests/Enigma.Backup.Core.Tests/Backups/BackupServiceTests.cs`
  - `tests/Enigma.Backup.Core.Tests/Encryption/Ebk1ContainerTests.cs`
  - `tests/Enigma.Backup.Core.Tests/Restoring/RestoreServiceTests.cs`
  - `tests/Enigma.Backup.Core.Tests/Scanning/InputScannerTests.cs`
  - `tests/Enigma.Backup.Core.Tests/TestSupport/Archives.cs`
  - `tests/Enigma.Backup.Core.Tests/Verification/ContentsCheckTests.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| How do the moved tests reach the shared helpers? | `using static` | The body of every test stays as it was, word for word, so the move can be checked by a script |

## Deviations & follow-ups

- None.

## Build/test evidence

- Baseline of the run: see [CODE-REVIEW-795F](CODE-REVIEW-795F.md).
- Debug and Release: 0 warnings, 0 errors. Tests: 915 in all, 910 passed, 0 failed, 5 skipped: the same numbers as before the split. Baseline: `docs/done/CODE-REVIEW-795F.md`.
- No fix cycle. The runner lists the same 301 test methods before and after. A script compared every member of the four files with the ones that replace them: each test is there, unchanged.
- The longest test file is now `PatternInputScanTests`, with 470 lines.

## Documentation sweep

- Nothing in `README.md`, `SECURITY.md`, `CLAUDE.md` or `docs/` described the old behaviour.
