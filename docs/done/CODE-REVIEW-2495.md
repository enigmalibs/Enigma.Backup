# CODE-REVIEW-2495 — [Low] ei:Icon in the app's markup

**Branch:** `review/code-review-2495-ei-icon`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

The icons in the app's own markup went through `PathIcon` and a geometry, which scales each drawing to its
own outline: a minus came out as wide as a folder. They are `<ei:Icon>` now, which keeps the square each
icon was drawn in, so the icons of a row of buttons share one scale.

## Files/modules touched

- Created:
  - `docs/done/CODE-REVIEW-2495.md`
- Modified:
  - `docs/plan/CODE-REVIEW-2495.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Desktop/Styles/PageHeader.axaml`
  - `src/Enigma.Backup.Desktop/Styles/Shared.axaml`
  - `src/Enigma.Backup.Desktop/Views/InputsEditor.axaml`
  - `src/Enigma.Backup.Desktop/Views/OutputEditor.axaml`
  - `src/Enigma.Backup.Desktop/Views/Pages/BackupPage.axaml`
  - `src/Enigma.Backup.Desktop/Views/Pages/PageHeader.cs`
  - `src/Enigma.Backup.Desktop/Views/Pages/ProfilesPage.axaml`
  - `src/Enigma.Backup.Desktop/Views/Pages/SettingsPage.axaml`
  - `src/Enigma.Backup.Desktop/Views/Pages/VerifyRestorePage.axaml`
  - `src/Enigma.Backup.Desktop/Views/PatternInputDialog.axaml`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The size | 18 in a button and 26 in the page header, for 15 and 22 | The square includes the icon's margin, so the drawing itself stays about as large as it was |
| The gap beside a label | 4, for 6 | The same margin adds to it |
| The page header | It takes an `Icon`, not a geometry | The finding names its tile too, and the property is ours to type |

## Deviations & follow-ups

- `PageHeader.IconData`, added by the previous item, became `Icon`.
- The rail and the `IconData` slots of the library's cards still take a geometry, as the plan says.

## Build/test evidence

- Baseline: the run's, in [CODE-REVIEW-B8A6](CODE-REVIEW-B8A6.md): 591 passed, 0 failed, 0 skipped; 0 warnings.
- After the change: Debug and Release builds with **0 warnings, 0 errors**; the whole suite **654 total, 654 passed, 0 failed, 0 skipped** (Core 299, Desktop 355; both test projects, run side by side).
- The four pages and every dialog, looked at before and after, in both themes: colours follow the button's
  state as before, and a button with an icon is 1 px taller.
- No test added: it is markup, which the headless view-model tests do not load.
- Fix budget: 0 cycles used.

## Documentation sweep

- Nothing to change.
