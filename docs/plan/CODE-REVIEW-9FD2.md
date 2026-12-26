# CODE-REVIEW-9FD2 — [Medium] Shared styles file

**Status:** DONE
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-9fd2-shared-styles`, cut from the run-branch tip.
**Run:** review/2026-12-26-solution-review-fixes

## Objective

A repeated look is one style, within reach of every window.

## Finding

`XAML-01`, severity **Medium**, in [the review of 2026-12-26](../review/2026-12-26-solution.md), which
gives the full reasoning and the recommended fix. Locations at `be2c381`:

- `src/Enigma.Backup.Desktop/Views/ErrorDecisionDialog.axaml:19`
- `src/Enigma.Backup.Desktop/Views/ErrorDecisionDialog.axaml:27`
- `src/Enigma.Backup.Desktop/Views/RestoreConflictDialog.axaml:24`
- `src/Enigma.Backup.Desktop/Views/RestoreConflictDialog.axaml:27`
- `src/Enigma.Backup.Desktop/Views/RestoreConflictDialog.axaml:30`
- `src/Enigma.Backup.Desktop/Views/PatternInputDialog.axaml:48`
- `src/Enigma.Backup.Desktop/Views/Pages/SettingsPage.axaml:70`
- `src/Enigma.Backup.Desktop/Views/UnhandledErrorDialog.axaml:40`
- `src/Enigma.Backup.Desktop/Views/RunView.axaml:17-19`
- `src/Enigma.Backup.Desktop/Views/PasswordDialog.axaml:27-30`
- `src/Enigma.Backup.Desktop/Views/PatternInputDialog.axaml:52-55`
- `src/Enigma.Backup.Desktop/Views/ProfileNameDialog.axaml:18-21`
- `src/Enigma.Backup.Desktop/Views/OutputEditor.axaml:18`
- `src/Enigma.Backup.Desktop/Views/PatternInputDialog.axaml:26`
- `src/Enigma.Backup.Desktop/Views/PatternInputDialog.axaml:29-30`
- `src/Enigma.Backup.Desktop/Views/PatternInputDialog.axaml:31`
- `src/Enigma.Backup.Desktop/Views/PatternInputDialog.axaml:43`

## Context & constraints

- The shared classes live in `MainWindow`'s `Window.Styles`, out of reach of `StartupErrorWindow`;
  `muted` is declared twice.
- Four groups are written inline: secondary text, the validation line, the 15-pixel icon, and
  `PatternInputDialog`'s button.

## Steps

1. Create `Styles/Shared.axaml` and include it in `Application.Styles` after `<FluentTheme />`.
2. Move `muted`, `section`, `glyphrow` and `inline` there; add `TextBlock.validation` and a 15-pixel
   icon class.
3. Replace the inline setters at the 17 locations; delete the duplicate in `RunView.axaml`.
4. Compare the dialogs and pages on screen before and after.

## Acceptance criteria

- No inline secondary-text brush, validation block or 15-pixel icon remains at the listed locations.
- The build has no `AVLN` warning, and the app looks the same.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- The page header (XAML-02), `ei:Icon` (XAML-03) and the monospace font (XAML-04).
- Release notes and the version: 1.6.0 is tagged, so both belong to the next release item.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| One item per finding, or one item with 36 phases | An item per finding | The request asks for a roadmap item per issue | The house default for a review, one item with a phase per finding |
| Styles that only `MainWindow` uses | Stay in `MainWindow` | They are not shared | Moving every style out |
