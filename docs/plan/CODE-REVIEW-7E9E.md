# CODE-REVIEW-7E9E — [Low] One monospace font resource

**Status:** TODO
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-7e9e-monospace-font`, cut from the run-branch tip.
**Run:** review/2026-12-26-solution-review-fixes

## Objective

Paths and stack traces are monospaced on Windows too.

## Finding

`XAML-04`, severity **Low**, in [the review of 2026-12-26](../review/2026-12-26-solution.md), which
gives the full reasoning and the recommended fix. Locations at `be2c381`:

- `src/Enigma.Backup.Desktop/Views/ErrorDecisionDialog.axaml:15`
- `src/Enigma.Backup.Desktop/Views/RestoreConflictDialog.axaml:21`
- `src/Enigma.Backup.Desktop/Views/UnhandledErrorDialog.axaml:58`

## Context & constraints

- `FontFamily="monospace"` is a fontconfig alias, repeated in three dialogs.

## Steps

1. One `FontFamily` resource, `Cascadia Mono, Consolas, DejaVu Sans Mono, monospace`, used at the three
   places.

## Acceptance criteria

- No `monospace` literal remains outside the resource.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- Shipping a font.
- Release notes and the version: 1.6.0 is tagged, so both belong to the next release item.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| One item per finding, or one item with 36 phases | An item per finding | The request asks for a roadmap item per issue | The house default for a review, one item with a phase per finding |
| Where it lives | Beside the app's other shared resources | `StartupErrorWindow` needs it too | `MainWindow`'s resources |
