# CODE-REVIEW-BFEB — [Low] Launcher creates the folder

**Branch:** `review/code-review-bfeb-launcher-creates-folder`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

The Settings page created the storage folder itself before asking for it to be opened, and swallowed the
failure. The launcher now makes sure the folder is there, so a folder that cannot be made ends in the
same log line as one the desktop will not open, and the view model touches no file.

## Files/modules touched

- Created:
  - `docs/done/CODE-REVIEW-BFEB.md`
- Modified:
  - `docs/plan/CODE-REVIEW-BFEB.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Desktop/Services/IShellLauncher.cs`
  - `src/Enigma.Backup.Desktop/Services/ShellLauncher.cs`
  - `src/Enigma.Backup.Desktop/ViewModels/SettingsPageViewModel.cs`
  - `tests/Enigma.Backup.Desktop.Tests/ViewModels/SettingsPageViewModelTests.cs`

## Decisions taken at build time

None beyond the plan.

## Deviations & follow-ups

- None. The view model's `_launcher` field is gone, since the command is all that used it.

## Build/test evidence

- Baseline: the run's, in [CODE-REVIEW-B8A6](CODE-REVIEW-B8A6.md): 591 passed, 0 failed, 0 skipped; 0 warnings.
- After the change: Debug and Release builds with **0 warnings, 0 errors**; the whole suite **654 total, 654 passed, 0 failed, 0 skipped** (Core 299, Desktop 355; both test projects, run side by side).
- Real app, run headless: asked for a folder that was not there, the launcher made it; asked for one that
  cannot be made, it logged the reason and threw nothing.
- 1 test changed: on a fresh install the page asks for the folder and leaves making it to the launcher.
- Fix budget: 0 cycles used.

## Documentation sweep

- Nothing to change.
