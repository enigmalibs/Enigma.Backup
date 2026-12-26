# CODE-REVIEW-9FD2 — [Medium] Shared styles file

**Branch:** `review/code-review-9fd2-shared-styles`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

Four looks were written out attribute by attribute in a dozen places, and the classes that did exist
lived in the main window's own styles, out of reach of `StartupErrorWindow`. `Styles/Shared.axaml` now
holds `muted`, `section`, `glyphrow` and `inline`, plus two new classes: `validation` (error colour,
wrapped, hidden while empty) and `glyph` (the 15-pixel icon). `App.axaml` includes it after
`<FluentTheme />`. The 17 locations of the finding use the classes, and the copy in `RunView` is gone.

## Files/modules touched

- Created:
  - `src/Enigma.Backup.Desktop/Styles/Shared.axaml`
  - `docs/done/CODE-REVIEW-9FD2.md`
- Modified:
  - `CLAUDE.md`
  - `docs/plan/CODE-REVIEW-9FD2.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Desktop/App.axaml`
  - `src/Enigma.Backup.Desktop/Views/ErrorDecisionDialog.axaml`
  - `src/Enigma.Backup.Desktop/Views/InputsEditor.axaml`
  - `src/Enigma.Backup.Desktop/Views/MainWindow.axaml`
  - `src/Enigma.Backup.Desktop/Views/OutputEditor.axaml`
  - `src/Enigma.Backup.Desktop/Views/Pages/SettingsPage.axaml`
  - `src/Enigma.Backup.Desktop/Views/PasswordDialog.axaml`
  - `src/Enigma.Backup.Desktop/Views/PatternInputDialog.axaml`
  - `src/Enigma.Backup.Desktop/Views/ProfileNameDialog.axaml`
  - `src/Enigma.Backup.Desktop/Views/RestoreConflictDialog.axaml`
  - `src/Enigma.Backup.Desktop/Views/RunView.axaml`
  - `src/Enigma.Backup.Desktop/Views/UnhandledErrorDialog.axaml`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| How `validation` hides | It binds its own `IsVisible` to its own `Text` | The three dialogs no longer repeat the converter, and an empty message is hidden as a null one is |
| `muted` on a `SelectableTextBlock` | `:is(TextBlock).muted` | The old selector did not match it, so the outcome's warnings asked for the class and did not get it |
| Styles only `MainWindow` uses | Left in `MainWindow` | They are not shared |

## Deviations & follow-ups

- One visible change: the warnings listed in a run's outcome are now in the secondary colour their class
  always asked for.

## Build/test evidence

- Baseline: the run's, in [CODE-REVIEW-B8A6](CODE-REVIEW-B8A6.md): 591 passed, 0 failed, 0 skipped; 0 warnings.
- After the change: Debug and Release builds with **0 warnings, 0 errors**; the whole suite **609 total, 609 passed, 0 failed, 0 skipped** (Core 274, Desktop 335; both test projects, run side by side).
- Real app, rendered headless before and after: the four pages in both themes and six of the seven dialogs
  are identical to the pixel. The restore conflict differs only in the time it shows.
- `AVLN` warnings: none. `EnigmaForegroundSecondaryBrush` is now set in `Shared.axaml` and in three named
  classes with other properties (`pageDescription`, About's `version` and `copyright`).
- Fix budget: 0 cycles used.

## Documentation sweep

- `CLAUDE.md`, *Architecture*: says where a shared look goes.
