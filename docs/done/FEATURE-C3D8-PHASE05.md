# FEATURE-C3D8-PHASE05 — Shell section on the Settings page

**Run:** feature/2027-01-02-enigma-shell-window

## Summary

The Settings page has a *Shell* section, after *Appearance*: two drop-downs for the navigation bar's side and entries, a
*Title bar* card that opens on five switches, and on Linux a number field for the rounded corners. Each change is on
screen and written at once.

## Files/modules touched

- Modified: `src/Enigma.Backup.Desktop/Views/Pages/SettingsPage.axaml` + `.cs`,
  `ViewModels/ShellSettingsViewModel.cs`; `README.md`, `docs/QA-CHECKLIST.md`, `docs/roadmap.md`,
  `docs/plan/FEATURE-C3D8.md`
- Created: this file

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| When the corner radius is written | On Enter, and when the field or the page is left | At every keystroke, 40 would leave the 4 typed on the way applied and written |
| The title bar's switches | In a card that is closed at first | Five rows that are set once, if ever, would push the rest of the page down |

## Deviations & follow-ups

- The maintainer's checklist has a Windows row for the new window (8.24): it was not run there.
- Fix cycles used: 0 of 3.

## Documentation sweep

- `README.md`: the theme, the title bar's buttons, what the Settings page holds.
- `docs/QA-CHECKLIST.md`: 1.4, 3.14 and 8.1 as the window is now; rows 8.18 to 8.24 for what is new.

## Build/test evidence

- Baseline: `FEATURE-C3D8-PHASE01.md`. Debug and Release, 0 warnings, 0 errors; 947 tests, 942 passed, 0 failed,
  5 skipped (explicit).
- The real `App` on Avalonia's headless platform, with the keyboard: each drop-down and each switch changes the window
  and back; 12 is applied on Enter and not before; 40, an empty field, `abc` and `3x` are refused and 12 stays applied
  and written; 8 is applied when the field is left. Nothing is cut off at 820 × 644, in both themes.
- Started on a stored `shell` block, the window has that look; started on a 1.9.0 file, the default one, with its theme
  and its check kept and nothing written.
