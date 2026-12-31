# CODE-REVIEW-C384 — [Medium] Ask about a mid-file read error

**Branch:** `review/code-review-c384-mid-file-read-error`
**Run:** review/2026-12-31-solution-review-fixes

## Summary

A file that stopped being readable half-way ended the whole backup, so one bad sector cost everything. It is now
the same question as a file that cannot be opened. Retry opens the file again and goes on from where it stopped,
because a handle does not come back when its drive does. Skip fills the entry with zeros up to the size its header
already promised, and lists the file with the number of bytes that are good. Abort ends the run as before.

## Files/modules touched

- Created:
  - `docs/done/CODE-REVIEW-C384.md`
  - `src/Enigma.Backup.Core/Backups/SourceFile.cs`
  - `tests/Enigma.Backup.Core.Tests/Backups/SourceReadFailureTests.cs`
- Modified:
  - `README.md`
  - `docs/plan/CODE-REVIEW-C384.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Core/Archiving/FixedLengthReadStream.cs`
  - `src/Enigma.Backup.Core/Backups/BackupService.cs`
  - `src/Enigma.Backup.Core/Errors/BackupFailedException.cs`
  - `src/Enigma.Backup.Core/Errors/SkippedEntry.cs`
  - `tests/Enigma.Backup.Core.Tests/Backups/BackupServiceTests.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Which kind of failure it is | Always a failed read, whatever error code the system gives | The file was open already, so "Access was denied" would send the user looking at permissions |
| Where the code lives | A class of its own, `SourceFile`, which opens a file, reopens it and asks | `BackupService` got shorter, and both questions about a source are in one place |
| Reading the source synchronously | Not supported any more | Neither archive writer does it, and it could not wait for an answer |

## Deviations & follow-ups

- The outcome lists a damaged copy under "Left out", with a reason that says the archive holds part of it.
- The bytes of a damaged copy count as read; the file does not count as archived.

## Build/test evidence

- Baseline of the run: see [CODE-REVIEW-795F](CODE-REVIEW-795F.md).
- Debug and Release with 0 warnings, 0 errors; **838 total, 833 passed, 0 failed, 5 skipped** (the explicit ones).
- 10 test cases added, with descriptors broken on Linux: Skip for each format, with the good part compared byte by
  byte and the files around it; Retry; Retry with the file gone, and with a shorter one; apply to all; Abort.
- `RunAsync_WhenASourceFailsMidEntry_NamesTheSource` moved there as the Abort test.
- Fix budget: 1 cycle used, for the kind of failure.

## Documentation sweep

- `README.md`: what a Skip half-way through a file leaves in the archive.
