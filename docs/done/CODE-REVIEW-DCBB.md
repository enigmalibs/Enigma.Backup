# CODE-REVIEW-DCBB — [High] Round trips of untidy trees

**Branch:** `review/code-review-dcbb-untidy-trees`
**Run:** review/2026-12-31-solution-review-fixes

## Summary

The round trips now run over a folder nobody tidied up: names with a backslash, colon, quotes, tab, line break and
spaces around them, a name of 255 characters, one letter and its decomposed twin, names that differ in case only,
dates from 1965 and 2200, modes, a link to a file and a named pipe. It goes through all five kinds of archive, and
the system's `tar` and `unzip` read the same tree out of ours. Files of 4.5 and 9 GiB have tests of their own that
only run on request.

## Files/modules touched

- Created:
  - `docs/done/CODE-REVIEW-DCBB.md`
  - `tests/Enigma.Backup.Core.Tests/Archiving/LargeFileTests.cs`
  - `tests/Enigma.Backup.Core.Tests/Archiving/UntidyTreeTests.cs`
  - `tests/Enigma.Backup.Core.Tests/TestSupport/StockTool.cs`
  - `tests/Enigma.Backup.Core.Tests/TestSupport/UntidyTree.cs`
- Modified:
  - `README.md`
  - `docs/plan/CODE-REVIEW-DCBB.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Core/Backups/BackupService.cs`
  - `tests/Enigma.Backup.Core.Tests/TestSupport/FileTree.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| A race found by the suite | Fixed here, in `BackupService.CreateArchive` | CODE-REVIEW-8488 brought it in: a run that lost the race for a name asked whether the partial file was still there, which it no longer was once the winner had renamed it, and so it failed. The error code answers that without looking again |
| `unzip` ends with "possible zip bomb" past 4 GiB | The test switches that check off, and the README says it is a false alarm | Python, `bsdtar` and `unzip` itself find every file intact, and extracting gives identical bytes. .NET offers no way to write the entry differently |

## Deviations & follow-ups

- The runner counts the five explicit tests as skipped; the plan expected them not to be counted.
- `README.md` said a zip has "no Zip64". Past 4 GiB it has, and always had.
- `RELEASENOTES.md` says the same about the release that brought zip; it is left as the record it is.

## Build/test evidence

- Baseline of the run: see [CODE-REVIEW-795F](CODE-REVIEW-795F.md).
- Debug and Release with 0 warnings, 0 errors; **830 total, 825 passed, 0 failed, 5 skipped** (the explicit ones).
- 9 test cases added to every run: 5 round trips, 1 on the warnings, 2 with `tar`, 1 with `unzip`.
- The explicit tests, run here on a real disk: `.tar.zst`, `.tar.zst.enc` and `.tar.gz` with 9 GiB, `.zip` with
  4.5 GiB of holes and 4.5 GiB of noise. **5 of 5 passed**, the last after switching off `unzip`'s check.
- The race: a probe with six runs at a time failed 110 times in 106,812 runs before, and 0 times in 114,150 after.
- Fix budget: 1 cycle used, for the race.

## Documentation sweep

- `README.md`: zip past 4 GiB, under "Restoring without Enigma.Backup".
