# CODE-REVIEW-7262 — [High] Runs off the UI thread

**Branch:** `review/code-review-7262-runs-off-ui-thread`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

`InputScanner.ScanAsync` never awaits, so a backup's whole scan ran on the thread that pressed Back up:
no dialog, no progress and no Cancel until the file system had been walked. `RunCoordinator.RunAsync` now
runs each operation through `Task.Run` and comes back to the UI thread for its outcome. Progress and
questions already went through `IUiDispatcher`, so nothing else had to change.

## Files/modules touched

- Created:
  - `docs/done/CODE-REVIEW-7262.md`
- Modified:
  - `CLAUDE.md`
  - `docs/plan/CODE-REVIEW-7262.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Desktop/ViewModels/RunCoordinator.cs`
  - `tests/Enigma.Backup.Desktop.Tests/ViewModels/RunCoordinatorTests.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Where the token goes | To `Task.Run` and to the operation | A run cancelled before the pool picks it up ends as cancelled, like any other |

## Deviations & follow-ups

- None against the plan. The scan itself is still synchronous, on a pool thread.

## Build/test evidence

- Baseline: the run's, in [CODE-REVIEW-B8A6](CODE-REVIEW-B8A6.md): 591 passed, 0 failed, 0 skipped; 0 warnings.
- After the change: Debug and Release builds with **0 warnings, 0 errors**; the whole suite **599 total, 599 passed, 0 failed, 0 skipped** (Core 268, Desktop 331; both test projects, run side by side).
- 2 tests added in `RunCoordinatorTests`: the caller gets its thread back while an operation holds its own,
  and Cancel reaches an operation that never awaits.
- Real app, rendered headless, on a tree of 60,000 files: 150 ms after Back up the run was still going, and
  the dialog was painted with *Scanning the inputs…* and its Cancel button.
- Fix budget: 0 cycles used.

## Documentation sweep

- `CLAUDE.md`, *A run lives in a dialog of its own*: says where the operation runs, and why.
