# FEATURE-C3D8-PHASE04 — Shell settings

**Run:** feature/2027-01-02-enigma-shell-window

## Summary

How the window looks is a `shell` block in `settings.json`: the navigation bar's side and entries, the icon, the title,
the three buttons and the corner radius. `ShellSettingsViewModel` changes it, through the one object the Settings page
writes, and the window follows each change at once. The controls come with PHASE05.

## Files/modules touched

- Created, in `src/Enigma.Backup.Desktop/`: `Settings/ShellSettings.cs`, `NavigationBarSide.cs`, `NavigationBarDisplay.cs`;
  `ViewModels/ShellSettingsViewModel.cs`, `NavigationBarSideOption.cs`, `NavigationBarDisplayOption.cs`;
  `Views/ShellLook.cs`
- Modified: `Settings/AppSettings.cs`, `AppSettingsStore.cs`, `ViewModels/SettingsPageViewModel.cs`,
  `Views/MainWindow.axaml.cs`, `Views/TitleBarButtons.axaml`; `CLAUDE.md`, `docs/roadmap.md`, `docs/plan/FEATURE-C3D8.md`
- Tests: `ViewModels/ShellSettingsViewModelTests.cs` and `Views/ShellLookTests.cs` (new), `Settings/AppSettingsStoreTests.cs`,
  `ViewModels/SettingsPageViewModelTests.cs`, `TestSupport/FakeAppSettingsStore.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| A name in the block that is no member | The whole file reads as the defaults | The rule the theme has already (QA 8.9); only a number that is no member is repaired |
| A hidden icon | Taken out of the title bar | Hidden in place, it keeps its room |
| The corner radius while it is typed | Each number in range applies at once | As every other setting does; anything else says what is expected and changes nothing |

## Deviations & follow-ups

- The drop-downs' entries are here already, as `ThemeOption` is for the theme: they are what the view model selects.
- Fix cycles used: 0 of 3.

## Documentation sweep

- `CLAUDE.md`: what the preferences are.

## Build/test evidence

- Baseline: `FEATURE-C3D8-PHASE01.md`. Debug and Release, 0 warnings, 0 errors; 947 tests, 942 passed, 0 failed,
  5 skipped (explicit). 24 tests are new.
- The real `App` on Avalonia's headless platform, at 1120 × 860 and 820 × 644: on each of the four sides, with each of the
  four displays, the rail is where it should be with every entry inside it, and an entry shows its page; a dialog covers
  the rail on each side; each button, the icon and the title go and come back; a radius of 99 is refused and 3 is written.
