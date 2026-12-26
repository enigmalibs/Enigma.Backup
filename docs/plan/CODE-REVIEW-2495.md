# CODE-REVIEW-2495 — [Low] ei:Icon in the app's markup

**Status:** TODO
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-2495-ei-icon`, cut from the run-branch tip.
**Run:** review/2026-12-26-solution-review-fixes

## Objective

Icons in the app's own markup share one optical size.

## Finding

`XAML-03`, severity **Low**, in [the review of 2026-12-26](../review/2026-12-26-solution.md), which
gives the full reasoning and the recommended fix. Locations at `be2c381`:

- `src/Enigma.Backup.Desktop/Views/InputsEditor.axaml:15` (9 uses)
- `src/Enigma.Backup.Desktop/Views/OutputEditor.axaml:18` (2 uses)
- `src/Enigma.Backup.Desktop/Views/PatternInputDialog.axaml:26` (3 uses)
- `src/Enigma.Backup.Desktop/Views/Pages/BackupPage.axaml:16` (2 uses)
- `src/Enigma.Backup.Desktop/Views/Pages/ProfilesPage.axaml:14` (8 uses)
- `src/Enigma.Backup.Desktop/Views/Pages/SettingsPage.axaml:14` (2 uses)
- `src/Enigma.Backup.Desktop/Views/Pages/VerifyRestorePage.axaml:13` (3 uses)

## Context & constraints

- 29 uses of `<PathIcon Data="{ei:IconGeometry X}"/>` drop the glyph's view box.
- The `IconData` slots of the library's controls only take a geometry and are not concerned.

## Steps

1. Replace each with `<ei:Icon Kind="X"/>` and point the selectors at `ei|Icon`.
2. Compare the pages on screen in both themes.

## Acceptance criteria

- No `PathIcon` with `ei:IconGeometry` remains in the app's own markup, unless its slot only takes a
  geometry.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- The rail, and the cards' `IconData`.
- Release notes and the version: 1.6.0 is tagged, so both belong to the next release item.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| One item per finding, or one item with 36 phases | An item per finding | The request asks for a roadmap item per issue | The house default for a review, one item with a phase per finding |
| Size | 15, as today | The change is about the view box, not the size | A larger icon |
