# CODE-REVIEW-5A28 — [High] Archive regular files only

**Branch:** `review/code-review-5a28-regular-files-only`
**Run:** review/2026-12-31-solution-review-fixes

## Summary

To .NET a named pipe, a socket and a device are empty files, and opening a pipe waits for whoever writes to it: a
backup of a folder holding one never ended, and Cancel did not help. The scan now asks the system what a file is
and leaves these out with a warning each. The question is asked again before a file is opened, because it may
have been replaced since. Links to files are still followed, and the scan now says so, once for all of them.

## Files/modules touched

- Created:
  - `docs/done/CODE-REVIEW-5A28.md`
  - `src/Enigma.Backup.Core/Scanning/FileTypes.cs`
  - `tests/Enigma.Backup.Core.Tests/Scanning/SpecialFileTests.cs`
  - `tests/Enigma.Backup.Core.Tests/TestSupport/NamedPipe.cs`
- Modified:
  - `docs/plan/CODE-REVIEW-5A28.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Core/Backups/BackupService.cs`
  - `src/Enigma.Backup.Core/Scanning/InputScanner.cs`
  - `src/Enigma.Backup.Core/Scanning/PatternInputWalk.cs`
  - `src/Enigma.Backup.Core/Scanning/ScanState.cs`
  - `src/Enigma.Backup.Core/Scanning/ScanWarningKind.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Size and date of a followed link | Those of the file it leads to | .NET gives the link's own, so the total was wrong by the size of the file, and the copy carried the date the link was made |
| A link that leads nowhere | Not said to have been followed; opening it asks, as before | Nothing was copied |

## Deviations & follow-ups

- Between asking what a file is and opening it there is still an instant in which it can be replaced.
- Where `statx` is missing (a system older than any .NET 10 supports), everything counts as a file, as before.

## Build/test evidence

- Baseline of the run: see [CODE-REVIEW-795F](CODE-REVIEW-795F.md).
- Debug and Release with 0 warnings, 0 errors; **813 total, 813 passed, 0 failed, 0 skipped**.
- 10 test cases added, with pipes made by `mkfifo`, a bound socket and `/dev/zero`: in a folder, as an input, matched
  by a pattern, behind a link, excluded, and put in place after the scan; links to files; dead and circular links.
- Fix budget: 1 cycle used, for a test that moved its pipe twice.

## Documentation sweep

- Nothing in `README.md`, `SECURITY.md`, `CLAUDE.md` or `docs/` said how links to files or special files are treated.
