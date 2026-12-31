# FEATURE-5494-PHASE01 — Choose a profile in a dialog

**Branch:** `feature/feature-5494-phase01-choose-profile`
**Run:** feature/2026-12-31-packages-profile-list

## Summary

On the Backup page the drop-down of profiles is now a card with the chosen profile's name and a `Choose…`
button. It opens a dialog over 80 % of the window: a search box, the list of profiles, and a summary of the
selected one. The list and its view model are made for the Profiles page too, which gets them in PHASE02.

## Files/modules touched

- Created, in `src/Enigma.Backup.Desktop/`:
  - `ViewModels/ProfileSummary.cs`, `ProfileListViewModel.cs`, `ProfileChooserViewModel.cs`
  - `Views/ProfileContents`, `ProfileDetails`, `ProfileBrowser`, `ProfileChooser` (`.axaml` + `.axaml.cs`), `Views/LargeDialogSize.cs`
  - `Services/IProfileDialogs.cs`, `ProfileDialogs.cs`
- Modified, there: `App.axaml.cs`, `Hosting/ServiceCollectionExtensions.cs`, `ViewModels/BackupPageViewModel.cs`, `ViewModels/ProfileCatalog.cs`, `Views/MainWindow.axaml` + `.cs`, `Views/Pages/BackupPage.axaml`
- Tests: created `ProfileSummaryTests`, `ProfileListViewModelTests`, `ProfileChooserViewModelTests`, `LargeDialogSizeTests`, `FakeProfileDialogs`; modified `Harness`, `BackupPageViewModelProfileModeTests`, `ServiceCollectionExtensionsTests`, `WindowEndToEndTests`
- Docs: `README.md`, `CLAUDE.md`, `docs/QA-CHECKLIST.md`, `docs/roadmap.md`, `docs/plan/FEATURE-5494.md`, this file

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| How the list follows the catalog | Its owner calls `Reload()`; it does not subscribe | The catalog lives as long as the app and would keep every closed chooser |
| How the list gets a height of its own | A `fill` class on the host turns off the library's scrolling of the content | One style, where binding to the viewer's viewport needs code |
| Text of the selected row | The second line takes the main text colour | The grey was hard to read on the selection's blue in the dark theme |

## Deviations & follow-ups

- The size follows the window's `SizeChanged`, attached once its controls exist. A first version followed
  `ClientSize`, which changes inside the base constructor: the app opened on its start-up error. No headless
  test creates the window, so only driving the app showed it.

## Documentation sweep

- README, *Using it*; QA checklist, 3.14 (new); `CLAUDE.md`: the third host, the seam.

## Build/test evidence

- Baseline: `docs/done/FEATURE-D02A-PHASE01.md`.
- Debug and Release: 0 warnings, 0 errors; **763 total, 763 passed, 0 failed, 0 skipped** in each (33 added).
- Driven in the real `App` on Avalonia's headless platform with real keys and clicks, 200 profiles: opens in
  about 0.2 s, filters in under 50 ms, 13 rows drawn. Search, ↑/↓, Enter, double-click, `Choose`, Escape and
  `Cancel` checked; both themes; 1120 × 860 and the minimum 820 × 600.
- The run, question, prompt and exclude scenarios of the earlier devs pass again.
- Fix budget: 2 cycles used.
