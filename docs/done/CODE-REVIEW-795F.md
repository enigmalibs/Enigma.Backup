# CODE-REVIEW-795F — [Critical] Restore every name archived

**Branch:** `review/code-review-795f-restore-every-name`
**Run:** review/2026-12-31-solution-review-fixes

## Summary

On Linux, a file whose name holds a backslash was archived without a word and ended the restore. It is now
written back under its own name, as is one with a colon. A name that really is no path inside the destination
(`..`, or a separator or colon on Windows) costs that one entry: it is listed as left out and the restore goes
on. The scan says, once for all of them, when names cannot be restored on Windows.

A second fault of the same kind, which the review had missed, is fixed too: a name holding a line break made a
tar whose header .NET's own reader refuses, so everything after it was out of reach. Such an entry now gets a
GNU header, which .NET and GNU tar both read.

## Files/modules touched

- Created: `docs/done/CODE-REVIEW-795F.md`
- Modified:
  - `src/Enigma.Backup.Core/Archiving/ArchiveEntryPath.cs`, `Archiving/TarEntryWriter.cs`
  - `src/Enigma.Backup.Core/PortableFileName.cs`
  - `src/Enigma.Backup.Core/Restoring/IRestoreService.cs`, `RestoreResult.cs`, `RestoreService.cs`
  - `src/Enigma.Backup.Core/Scanning/InputScanner.cs`, `ScanState.cs`, `ScanWarningKind.cs`
  - `tests/Enigma.Backup.Core.Tests/Archiving/RoundTripTests.cs`, `ZipFormatTests.cs`
  - `tests/Enigma.Backup.Core.Tests/Restoring/RestoreServiceTests.cs`, `Scanning/InputScannerTests.cs`
  - `docs/plan/CODE-REVIEW-795F.md`, `docs/roadmap.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Where unportable names are counted | Once, over the finished entry list | The scanner and the pattern walk both feed it, and what a pattern did not select is not counted |
| Rule for "Windows cannot hold it" | `PortableFileName.IsUsableOnWindows`, shared with `IsValid` | One list of characters and reserved names |

## Deviations & follow-ups

- An archive written by 1.8.0 or earlier that holds a name with a line break still cannot be restored past it
  by this app. Stock `tar` reads it, once the archive is decrypted. For the release notes.

## Build/test evidence

- **Run baseline** (run branch `review/2026-12-31-solution-review-fixes` @ `c3b0c0d`, before this dev):
  - `dotnet build Enigma.Backup.slnx` and `-c Release`: 0 warnings, 0 errors;
  - `dotnet test --solution Enigma.Backup.slnx`: 764 total, 764 passed, 0 failed, 0 skipped;
  - no pre-existing warnings or failures.
- Both faults were reproduced through the real services before the change.
- After: Debug and Release with 0 warnings, 0 errors; **775 total, 775 passed, 0 failed, 0 skipped**.
- 11 test cases added; the two theories that pinned the refusal of `..` now pin that the entry is left out,
  nothing is written outside, and the entry after it is restored.
- Fix budget: 0 cycles used.

## Documentation sweep

- Nothing in `README.md`, `SECURITY.md`, `CLAUDE.md` or `docs/QA-CHECKLIST.md` described the old behaviour.
