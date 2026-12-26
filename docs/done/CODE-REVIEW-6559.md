# CODE-REVIEW-6559 — [Low] async void handlers delegate

**Branch:** `review/code-review-6559-async-void-handlers`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

The handler that copies an error's details and the one that shows a failed start did their work in
`async void`, where a failure goes to the dispatcher. Each now calls a method that catches its own: a
clipboard that cannot be written is said on the button and logged, and a failed start that cannot be shown
is logged and closes the window. The three `ConfigureAwait(true)` are gone.

## Files/modules touched

- Created:
  - `docs/done/CODE-REVIEW-6559.md`
- Modified:
  - `docs/plan/CODE-REVIEW-6559.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Desktop/App.axaml.cs`
  - `src/Enigma.Backup.Desktop/Services/DialogService.cs`
  - `src/Enigma.Backup.Desktop/Services/ShellLauncher.cs`
  - `src/Enigma.Backup.Desktop/Views/StartupErrorWindow.axaml.cs`
  - `src/Enigma.Backup.Desktop/Views/UnhandledErrorDialog.axaml`
  - `src/Enigma.Backup.Desktop/Views/UnhandledErrorDialog.axaml.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| How the two views log | They are handed a logger, by `DialogService` and by `App` | The failed start has no container to ask, and a logger is what `App` has at hand there |
| What a failed copy looks like | The button's label says so | A second error in the dialog that shows the first would say less |

## Deviations & follow-ups

- Not exercised: the start-up window failing to show its own dialog. It has no seam to make it fail.

## Build/test evidence

- Baseline: the run's, in [CODE-REVIEW-B8A6](CODE-REVIEW-B8A6.md): 591 passed, 0 failed, 0 skipped; 0 warnings.
- After the change: Debug and Release builds with **0 warnings, 0 errors**; the whole suite **668 total, 668 passed, 0 failed, 0 skipped** (Core 299, Desktop 369; both test projects, run side by side).
- Real app, headless: with a clipboard that throws, nothing escapes, the label changes and the log has the
  reason; with a free one the label is back. A start broken by an invalid `appsettings.json` beside the app
  still shows its dialog.
- No `ConfigureAwait` is left in the Desktop.
- No test added: both are views, which the headless view-model tests do not load.
- Fix budget: 0 cycles used.

## Documentation sweep

- Nothing to change.
