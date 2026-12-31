# CODE-REVIEW-7DA3 — [Medium] Log what a run left out

**Branch:** `review/code-review-7da3-log-left-out`
**Run:** review/2026-12-31-solution-review-fixes

## Summary

The log file is the only record of a run once its dialog is closed, and it held one sentence per run. It now also
has the outcome's figures, the archive's full path among them, and the two lists the dialog shows: what was left
out, with the reasons, and the warnings.

## Files/modules touched

- Created:
  - `docs/done/CODE-REVIEW-7DA3.md`
- Modified:
  - `README.md`
  - `docs/plan/CODE-REVIEW-7DA3.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Desktop/ViewModels/RunCoordinator.cs`
  - `tests/Enigma.Backup.Desktop.Tests/TestSupport/Harness.cs`
  - `tests/Enigma.Backup.Desktop.Tests/ViewModels/RunCoordinatorTests.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| One log entry per list, or one per file | One per list, a line for each file | The list stays in one piece, and the log file is opened once and not a hundred times |
| Runs that were cancelled or failed | Their lists are logged as well | An unfinished file that could not be deleted is named there |

## Deviations & follow-ups

- None.

## Build/test evidence

- Baseline of the run: see [CODE-REVIEW-795F](CODE-REVIEW-795F.md).
- Debug and Release with 0 warnings, 0 errors; **845 total, 840 passed, 0 failed, 5 skipped** (the explicit ones).
- 2 tests added: the figures and both lists, and a list of 1,234 entries cut after 100.
- Fix budget: 0 cycles used.

## Documentation sweep

- `README.md`: the sentence on what the log holds.
