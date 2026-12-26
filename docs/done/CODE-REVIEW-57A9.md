# CODE-REVIEW-57A9 — [Low] PageHeader control

**Branch:** `review/code-review-57a9-page-header`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

The icon tile, title and sentence at the top of a page were ten lines copied onto four pages, with their
look in six styles in `MainWindow`. They are now a `PageHeader` control with `IconData`, `Title` and
`Description`, whose control theme holds the whole look.

## Files/modules touched

- Created:
  - `src/Enigma.Backup.Desktop/Styles/PageHeader.axaml`
  - `src/Enigma.Backup.Desktop/Views/Pages/PageHeader.cs`
  - `docs/done/CODE-REVIEW-57A9.md`
- Modified:
  - `docs/plan/CODE-REVIEW-57A9.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Desktop/App.axaml`
  - `src/Enigma.Backup.Desktop/Views/MainWindow.axaml`
  - `src/Enigma.Backup.Desktop/Views/Pages/BackupPage.axaml`
  - `src/Enigma.Backup.Desktop/Views/Pages/ProfilesPage.axaml`
  - `src/Enigma.Backup.Desktop/Views/Pages/SettingsPage.axaml`
  - `src/Enigma.Backup.Desktop/Views/Pages/VerifyRestorePage.axaml`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Where the theme lives | `Styles/PageHeader.axaml`, merged into `Application.Resources` after the library's dictionary | The project's rule for control themes of its own |
| The column's width | Still the `pageColumn` class, set by each page | It is shared with the cards and the action bar, and keeps the three in line |

## Deviations & follow-ups

- None.

## Build/test evidence

- Baseline: the run's, in [CODE-REVIEW-B8A6](CODE-REVIEW-B8A6.md): 591 passed, 0 failed, 0 skipped; 0 warnings.
- After the change: Debug and Release builds with **0 warnings, 0 errors**; the whole suite **654 total, 654 passed, 0 failed, 0 skipped** (Core 299, Desktop 355; both test projects, run side by side).
- The four pages, in both themes, before and after: no pixel differs by more than 8 levels in 255. What
  differs at all is the anti-aliasing along the icon tile's left edge.
- No test added: it is markup, which the headless view-model tests do not load.
- Fix budget: 0 cycles used.

## Documentation sweep

- Nothing to change.
