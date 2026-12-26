# CODE-REVIEW-80A8 — [Low] Split the two 500-line files

**Branch:** `review/code-review-80a8-split-large-files`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

`InputScanner` held two tree walks, and `RestoreService` two readers and all of the writing. The pattern
walk is now `PatternInputWalk`, with what both walks share in `ScanState`. The writing is now
`EntryRestorer`, which both readers feed. The two files went from 611 and 638 lines to 265 and about 330,
and none of the new ones is over 250.

## Files/modules touched

- Created:
  - `src/Enigma.Backup.Core/Restoring/ArchivedEntry.cs`
  - `src/Enigma.Backup.Core/Restoring/EntryRestorer.cs`
  - `src/Enigma.Backup.Core/Restoring/RestoreState.cs`
  - `src/Enigma.Backup.Core/Restoring/RestoredDirectory.cs`
  - `src/Enigma.Backup.Core/Scanning/PatternInputWalk.cs`
  - `src/Enigma.Backup.Core/Scanning/ScanState.cs`
  - `docs/done/CODE-REVIEW-80A8.md`
- Modified:
  - `docs/plan/CODE-REVIEW-80A8.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Core/Restoring/RestoreService.cs`
  - `src/Enigma.Backup.Core/Scanning/InputScanner.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The shape of the new classes | Static, taking the state as before | It keeps the change a move, which can be checked line by line |
| Where the shared scan rules go | Methods of `ScanState` | Each one reads and changes nothing else |

## Deviations & follow-ups

- None.

## Build/test evidence

- Baseline: the run's, in [CODE-REVIEW-B8A6](CODE-REVIEW-B8A6.md): 591 passed, 0 failed, 0 skipped; 0 warnings.
- After the change: Debug and Release builds with **0 warnings, 0 errors**; the whole suite **676 total, 676 passed, 0 failed, 0 skipped** (Core 305, Desktop 371; both test projects, run side by side).
- No test was edited, and all pass.
- Every line of the two old files was compared with the new ones: only names, signatures and the new
  summaries differ.
- Fix budget: 0 cycles used.

## Documentation sweep

- Nothing to change: `CLAUDE.md` names the two services, and what it says of them still holds.
