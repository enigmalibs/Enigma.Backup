# CODE-REVIEW-3AD8 — [Medium] Host content root and dispose

**Branch:** `review/code-review-3ad8-host-content-root`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

`Host.CreateApplicationBuilder()` takes the working directory as its content root, so an
`appsettings.json` in whatever folder the app was started from became this app's configuration. The
content root is now the folder of the executable. On exit the host is disposed after it has stopped.

## Files/modules touched

- Created:
  - `docs/done/CODE-REVIEW-3AD8.md`
- Modified:
  - `docs/plan/CODE-REVIEW-3AD8.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Desktop/App.axaml.cs`

## Decisions taken at build time

None beyond the plan.

## Deviations & follow-ups

- None. `Compose` keeps the host in a local, so the exit handler stops and disposes the one it started.

## Build/test evidence

- Baseline: the run's, in [CODE-REVIEW-B8A6](CODE-REVIEW-B8A6.md): 591 passed, 0 failed, 0 skipped; 0 warnings.
- After the change: Debug and Release builds with **0 warnings, 0 errors**; the whole suite **651 total, 651 passed, 0 failed, 0 skipped** (Core 297, Desktop 354; both test projects, run side by side).
- Real app, run headless from a folder whose `appsettings.json` is not valid JSON: before, the start
  failed (seen in LOG-01); now the main window opens and the content root is the app's own folder.
- After exit, its service provider refuses to resolve: the host has been disposed.
- No test added: `App` needs a running Avalonia, which the headless view-model tests leave out.
- Fix budget: 0 cycles used.

## Documentation sweep

- Nothing to change.
