# BUG-91FE — Progress floods the window

**Branch:** `bugfix/bug-91fe-coalesce-progress`
**Run:** feature/2026-12-26-release-1-7-0

## Summary

Core reports progress twice per file, and each report was queued for the window's thread ahead of clicks.
On a tree of many small files the archive was done in a second and the window stayed frozen for five more,
Cancel included. `DispatchedProgress` now keeps the latest report only, with one job at most waiting to
show it, and that job goes after clicks and repaints (`IUiDispatcher.PostWhenIdle`). Backup, restore and
verification all report through it.

`CODE-REVIEW-7262` had moved the operation off the window's thread, which freed the scan and let the
reports arrive faster. Its record measured the scan only, so it did not see this.

## Files/modules touched

- Modified:
  - `src/Enigma.Backup.Desktop/Services/DispatchedProgress.cs`, `IUiDispatcher.cs`, `AvaloniaUiDispatcher.cs`
  - `tests/Enigma.Backup.Desktop.Tests/ViewModels/RunContextTests.cs`, `TestSupport/ImmediateUiDispatcher.cs`
  - `CLAUDE.md`, `docs/roadmap.md`, `docs/plan/BUG-91FE.md`
- Created: `docs/done/BUG-91FE.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The priority of the job | Below a click's (`Background`) | Measured: with one job at normal priority a click still waits 106–119 ms, and 54–55 ms below it |

## Deviations & follow-ups

- None.

## Build/test evidence

- **Baseline of the run**, on the run branch before its first dev: Debug and Release with 0 warnings, 0
  errors; **722 tests, 722 passed, 0 failed, 0 skipped**.
- After the change: Debug and Release with **0 warnings, 0 errors**; **725 total, 725 passed, 0 failed, 0
  skipped** in each.
- 3 tests added in `RunContextTests`; the first fails on the old code by construction (10,000 jobs, not
  one).
- The plan's measurement again, on 60,000 small files, five runs:

  | Build | Archive complete | Outcome shown | Longest wait of a click |
  |---|---|---|---|
  | 1.6.0 | 1.2–1.4 s | 3.6–5.0 s | 3.6–5.0 s |
  | `develop` at 9833990 | 1.1 s | 5.8–6.0 s | 5.6–5.7 s |
  | This change | 0.9–1.0 s | 0.9–1.0 s | 54–77 ms |

  The progress bar still moves: about 60 different values seen in that second.
- Fix budget: 0 cycles used.
