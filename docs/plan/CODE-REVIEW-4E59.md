# CODE-REVIEW-4E59 — [Low] Cancellation tokens in the Desktop

**Status:** TODO
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-4e59-desktop-tokens`, cut from the run-branch tip.
**Run:** review/2026-12-26-solution-review-fixes

## Objective

Profile calls can be abandoned, and stop when the app closes.

## Finding

`ASYNC-04`, severity **Low**, in [the review of 2026-12-26](../review/2026-12-26-solution.md), which
gives the full reasoning and the recommended fix. Locations at `be2c381`:

- `src/Enigma.Backup.Desktop/Services/IRunDialog.cs:30`
- `src/Enigma.Backup.Desktop/Services/IShellLauncher.cs:23`
- `src/Enigma.Backup.Desktop/ViewModels/ProfileCatalog.cs:74`
- `src/Enigma.Backup.Desktop/ViewModels/ProfileCatalog.cs:81`
- `src/Enigma.Backup.Desktop/ViewModels/ProfileCatalog.cs:85`
- `src/Enigma.Backup.Desktop/ViewModels/ProfilesPageViewModel.cs:273`
- `src/Enigma.Backup.Desktop/ViewModels/ProfilesPageViewModel.cs:305`
- `src/Enigma.Backup.Desktop/ViewModels/ProfilesPageViewModel.cs:333`
- `src/Enigma.Backup.Desktop/ViewModels/ProfilesPageViewModel.cs:354`
- `src/Enigma.Backup.Desktop/ViewModels/ProfilesPageViewModel.cs:381`

## Context & constraints

- `IProfileStore` takes a token everywhere and the Desktop never passes one; three asynchronous members
  have no token parameter.

## Steps

1. Add the parameter to `IRunDialog.ShowAsync`, `IShellLauncher.OpenFolderAsync` and
   `ProfileCatalog.ReloadAsync`.
2. Pass a token to every store call: one source, cancelled when the app closes.
3. A cancelled call is not reported as an error. Tests.

## Acceptance criteria

- No store call in the Desktop omits the token.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- A timeout, or a Cancel button on profile operations.
- Release notes and the version: 1.6.0 is tagged, so both belong to the next release item.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| One item per finding, or one item with 36 phases | An item per finding | The request asks for a roadmap item per issue | The house default for a review, one item with a phase per finding |
| Who owns the token | One app-lifetime source, cancelled on shutdown | The finding asks for no more | One source per page |
