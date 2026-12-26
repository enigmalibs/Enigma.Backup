# CODE-REVIEW-57A9 — [Low] PageHeader control

**Status:** TODO
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-57a9-page-header`, cut from the run-branch tip.
**Run:** review/2026-12-26-solution-review-fixes

## Objective

The page header is one control.

## Finding

`XAML-02`, severity **Low**, in [the review of 2026-12-26](../review/2026-12-26-solution.md), which
gives the full reasoning and the recommended fix. Locations at `be2c381`:

- `src/Enigma.Backup.Desktop/Views/Pages/BackupPage.axaml:14-23`
- `src/Enigma.Backup.Desktop/Views/Pages/VerifyRestorePage.axaml:11-20`
- `src/Enigma.Backup.Desktop/Views/Pages/ProfilesPage.axaml:12-21`
- `src/Enigma.Backup.Desktop/Views/Pages/SettingsPage.axaml:12-21`

## Context & constraints

- Four pages repeat ten lines that differ by an icon, a title and a sentence.

## Steps

1. A `PageHeader` control with `IconData`, `Title` and `Description`; its styles leave `MainWindow`.
2. Use it on the four pages, and compare them on screen.

## Acceptance criteria

- No page declares the header's structure.
- The four headers look the same as before.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- The action bar and the page column.
- Release notes and the version: 1.6.0 is tagged, so both belong to the next release item.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| One item per finding, or one item with 36 phases | An item per finding | The request asks for a roadmap item per issue | The house default for a review, one item with a phase per finding |
| Kind of control | A templated control with a control theme | It has properties and no logic | A `UserControl` |
