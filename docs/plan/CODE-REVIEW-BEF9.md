# CODE-REVIEW-BEF9 — [Low] Buttons grow with their text

**Status:** DONE
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-bef9-button-min-height`, cut from the run-branch tip.
**Run:** review/2026-12-26-solution-review-fixes

## Objective

A button is never shorter than its label.

## Finding

`XAML-05`, severity **Low**, in [the review of 2026-12-26](../review/2026-12-26-solution.md), which
gives the full reasoning and the recommended fix. Locations at `be2c381`:

- `src/Enigma.Backup.Desktop/Views/Pages/BackupPage.axaml:41`
- `src/Enigma.Backup.Desktop/Views/Pages/VerifyRestorePage.axaml:30`
- `src/Enigma.Backup.Desktop/Views/Pages/VerifyRestorePage.axaml:41`
- `src/Enigma.Backup.Desktop/Views/Pages/SettingsPage.axaml:54`
- `src/Enigma.Backup.Desktop/Views/Pages/SettingsPage.axaml:74`

## Context & constraints

- Five buttons set `Height` to 32 or 34.

## Steps

1. `MinHeight` in place of `Height` on the five.

## Acceptance criteria

- No button in `Views/` has a fixed `Height`.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- Their size at the default font, which does not change.
- Release notes and the version: 1.6.0 is tagged, so both belong to the next release item.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| One item per finding, or one item with 36 phases | An item per finding | The request asks for a roadmap item per issue | The house default for a review, one item with a phase per finding |
| A class for it | No | Two different heights on five buttons | A shared button class |
