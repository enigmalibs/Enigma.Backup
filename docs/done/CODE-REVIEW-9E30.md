# CODE-REVIEW-9E30 — [Medium] Destination failure tests

**Branch:** `review/code-review-9e30-destination-failure-tests`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

The review found no test on the destination's side: nothing cancelled a restore mid-file, filled a disk
or cancelled a verification. EXC-01, EXC-02, EXC-03 and PERF-01 each brought the test of what they fixed.
This adds the two that were still missing: a verification cancelled part-way, plain and encrypted, and a
disk that fills up in the middle of a restored file, from a tar and from a zip.

## Files/modules touched

- Created:
  - `docs/done/CODE-REVIEW-9E30.md`
- Modified:
  - `docs/plan/CODE-REVIEW-9E30.md`
  - `docs/roadmap.md`
  - `tests/Enigma.Backup.Core.Tests/Restoring/RestoreServiceTests.cs`
  - `tests/Enigma.Backup.Core.Tests/Verification/VerificationServiceTests.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| A full disk during a restore | Tested too, though the finding only names the backup's | It is the same failure on the other side, and it must not be reported as a damaged archive |

## Deviations & follow-ups

- None. No new test found a defect.

## Build/test evidence

- Baseline: the run's, in [CODE-REVIEW-B8A6](CODE-REVIEW-B8A6.md): 591 passed, 0 failed, 0 skipped; 0 warnings.
- After the change: Debug and Release builds with **0 warnings, 0 errors**; the whole suite **636 total, 636 passed, 0 failed, 0 skipped** (Core 291, Desktop 345; both test projects, run side by side).
- Restore stopped mid-file: `RestoreAsync_CancelledInTheMiddleOfAFile_…`, `…_CancelledInTheMiddleOfANewFile_…`,
  `…_OfAnArchiveCutShortInsideAFile_…` (EXC-01), and `…_WhenTheDiskFillsUpInTheMiddleOfAFile_…` (new).
- Backup whose output cannot be written: `RunAsync_WhenTheDiskFillsUp_NamesTheArchiveAndNotTheFileInFlight`
  and `RunAsync_WhenTheOutputFolderCannotBeMade_SaysSo` (EXC-02).
- Output name already taken: `RunAsync_SeveralAtOnceUnderOneName_LeavesEveryoneTheirOwnArchive` (EXC-03).
- Cancelled verification: `VerifyAsync_CancelledPartWay_StopsReadingAndKeepsTheArchive` (new).
- Thread of a run: `ARun_GivesTheCallersThreadBackWhileTheOperationIsStillWorking` (PERF-01).
- Fix budget: 1 cycle used (a missing `using` and a wrong property name in a new test).

## Documentation sweep

- Nothing to change.
