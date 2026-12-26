# CODE-REVIEW-1AAC — [Medium] Fewer page dependencies

**Status:** TODO
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-1aac-page-dependencies`, cut from the run-branch tip.
**Run:** review/2026-12-26-solution-review-fixes

## Objective

No page view model takes more than five constructor dependencies.

## Finding

`SOLID-03`, severity **Medium**, in [the review of 2026-12-26](../review/2026-12-26-solution.md), which
gives the full reasoning and the recommended fix. Locations at `be2c381`:

- `src/Enigma.Backup.Desktop/ViewModels/BackupPageViewModel.cs:58`
- `src/Enigma.Backup.Desktop/ViewModels/ProfilesPageViewModel.cs:49`
- `src/Enigma.Backup.Desktop/ViewModels/VerifyRestorePageViewModel.cs:38`

## Context & constraints

- `BackupPageViewModel` has seven, `ProfilesPageViewModel` and `VerifyRestorePageViewModel` six.
  SOLID-02 changes the first.
- Two pages take `IUiDispatcher` only to build the `DispatchedProgress` they hand to a run.

## Steps

1. `RunCoordinator` takes `IUiDispatcher` and hands each operation a way to build its progress reporter.
2. Drop `IUiDispatcher` from the two pages.
3. Bring `ProfilesPageViewModel` to five or fewer by moving a responsibility out, not by bundling
   parameters.
4. Update the harness and the tests.

## Acceptance criteria

- Every page view model takes five or fewer dependencies.
- No page names `IUiDispatcher`.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- The library's services, which no view model takes.
- Release notes and the version: 1.6.0 is tagged, so both belong to the next release item.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| One item per finding, or one item with 36 phases | An item per finding | The request asks for a roadmap item per issue | The house default for a review, one item with a phase per finding |
| How `ProfilesPageViewModel` loses one | Move work it shares with `ProfileCatalog` there | The catalog already owns the store's reading side | A parameter object that only hides the count |
