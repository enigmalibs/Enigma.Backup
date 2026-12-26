# CODE-REVIEW-BFEB — [Low] Launcher creates the folder

**Status:** DONE
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-bfeb-launcher-creates-folder`, cut from the run-branch tip.
**Run:** review/2026-12-26-solution-review-fixes

## Objective

No view model touches the file system.

## Finding

`SOLID-05`, severity **Low**, in [the review of 2026-12-26](../review/2026-12-26-solution.md), which
gives the full reasoning and the recommended fix. Locations at `be2c381`:

- `src/Enigma.Backup.Desktop/ViewModels/SettingsPageViewModel.cs:141`

## Context & constraints

- `SettingsPageViewModel` calls `Directory.CreateDirectory` and swallows the failure.

## Steps

1. `ShellLauncher.OpenFolderAsync` makes sure the folder exists, and logs when it cannot.
2. The view model only asks. Update the interface's documentation and the tests.

## Acceptance criteria

- `SettingsPageViewModel` has no `System.IO` call but path arithmetic.
- Open folder on a fresh install still opens the folder.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- Opening anything but a folder.
- Release notes and the version: 1.6.0 is tagged, so both belong to the next release item.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| One item per finding, or one item with 36 phases | An item per finding | The request asks for a roadmap item per issue | The house default for a review, one item with a phase per finding |
| Which seam | `IShellLauncher` | It already owns the outcome of opening | `EnsureExists` on the settings store |
