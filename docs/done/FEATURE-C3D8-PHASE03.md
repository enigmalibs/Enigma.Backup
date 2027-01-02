# FEATURE-C3D8-PHASE03 — Title bar buttons

**Run:** feature/2027-01-02-enigma-shell-window

## Summary

The title bar has three buttons on its right, before the window's own: the other theme, About and Settings. The theme
button chooses the theme that is not on screen, from *System* too, and its icon and text follow the system's changes.
The theme and About buttons are the Settings page's own commands, so the page and the file stay in step.

## Files/modules touched

- Created: `src/Enigma.Backup.Desktop/Views/TitleBarButtons.axaml` + `.cs`, this file
- Modified: `src/Enigma.Backup.Desktop/Services/IThemeSwitcher.cs`, `ThemeSwitcher.cs`;
  `ViewModels/MainWindowViewModel.cs`, `SettingsPageViewModel.cs`; `Views/MainWindow.axaml` + `.cs`,
  `Views/WindowDialogs.axaml.cs`; `docs/QA-CHECKLIST.md`, `docs/roadmap.md`, `docs/plan/FEATURE-C3D8.md`
- Tests: `TestSupport/FakeThemeSwitcher.cs`, `ViewModels/MainWindowViewModelTests.cs`, `SettingsPageViewModelTests.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Where the theme command lives | `SettingsPageViewModel`, not `MainWindowViewModel` as planned | It changes that view model's own state, and the window already reaches it through `SettingsPage` |
| The button's text | *Switch to the light theme* or *dark* | It says what this click does, and serves as the accessible name |

## Deviations & follow-ups

- PHASE02's step 5 is done here: the buttons are disabled while a profile's form or a run is open.
- Fix cycles used: 0 of 3.

## Documentation sweep

- `docs/QA-CHECKLIST.md`: where About is opened from, and the row that said no gear or ⓘ is left elsewhere (8.15).

## Build/test evidence

- Baseline: `FEATURE-C3D8-PHASE01.md`. Debug and Release, 0 warnings, 0 errors; 923 tests, 918 passed, 0 failed,
  5 skipped (explicit). 8 tests are new.
- The real `App` on Avalonia's headless platform: each button has the bar's height, a tooltip and the same accessible
  name; the theme button goes from the system's theme to dark and back, and `settings.json` follows; Settings shows its
  page and its rail entry; About opens; the three do nothing under a question or a profile's form.
