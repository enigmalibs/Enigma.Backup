# CODE-REVIEW-E70E — [Low] Observe discarded HideAsync

**Branch:** `review/code-review-e70e-observe-hideasync`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

Four calls that close a dialog discarded their task, so a failure in one was seen only when the garbage
collector came across it. `Task.ReportFault()` lets such a task go on alone and hands its failure to the
safety net as it happens.

## Files/modules touched

- Created:
  - `src/Enigma.Backup.Desktop/Services/DiscardedTaskExtensions.cs`
  - `tests/Enigma.Backup.Desktop.Tests/Services/DiscardedTaskExtensionsTests.cs`
  - `docs/done/CODE-REVIEW-E70E.md`
- Modified:
  - `docs/plan/CODE-REVIEW-E70E.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Desktop/Services/DialogService.cs`
  - `src/Enigma.Backup.Desktop/Services/RunDialog.cs`
  - `src/Enigma.Backup.Desktop/Views/StartupErrorWindow.axaml.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| What a cancelled task counts as | Nothing to report | The safety net ignores requested cancellations too |

## Deviations & follow-ups

- `UnhandledErrorReporter` also discards a task, its own `PresentAsync`. It is not one of the finding's four
  and was left alone: the reporter is what the helper reports to.

## Build/test evidence

- Baseline: the run's, in [CODE-REVIEW-B8A6](CODE-REVIEW-B8A6.md): 591 passed, 0 failed, 0 skipped; 0 warnings.
- After the change: Debug and Release builds with **0 warnings, 0 errors**; the whole suite **668 total, 668 passed, 0 failed, 0 skipped** (Core 299, Desktop 369; both test projects, run side by side).
- 2 tests added: a failure is reported once, as it happens; a success and a cancellation are not.
- Fix budget: 0 cycles used.

## Documentation sweep

- Nothing to change.
