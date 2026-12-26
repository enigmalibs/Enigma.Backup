# CODE-REVIEW-5304 — [Medium] Editor factory, singleton shell

**Status:** DONE
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-5304-editor-factory`, cut from the run-branch tip.
**Run:** review/2026-12-26-solution-review-fixes

## Objective

"An editor each" is stated by the code instead of resting on one registration's lifetime.

## Finding

`SOLID-02`, severity **Medium**, in [the review of 2026-12-26](../review/2026-12-26-solution.md), which
gives the full reasoning and the recommended fix. Locations at `be2c381`:

- `src/Enigma.Backup.Desktop/Hosting/ServiceCollectionExtensions.cs:77-79`
- `src/Enigma.Backup.Desktop/ViewModels/BackupPageViewModel.cs:58-65`
- `src/Enigma.Backup.Desktop/ViewModels/BackupPageViewModel.cs:75-78`
- `src/Enigma.Backup.Desktop/ViewModels/ProfilesPageViewModel.cs:52`

## Context & constraints

- `BackupPageViewModel` takes two `ProfileEditorViewModel`s and `ProfilesPageViewModel` one; a
  `ReferenceEquals` guard covers one pair of the three.
- `MainWindow` and `MainWindowViewModel` are transient, where the house rule is one per app.

## Steps

1. Register `Func<ProfileEditorViewModel>`, built on the container, and take it in both page view
   models.
2. Remove the guard. Register `MainWindow` and `MainWindowViewModel` as singletons.
3. Update the composition tests and the test harness.

## Acceptance criteria

- The three editors are three objects whatever lifetime the editor is registered with.
- The shell and its view model resolve to one instance each, pinned by a test.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- The number of constructor dependencies (SOLID-03).
- Release notes and the version: 1.6.0 is tagged, so both belong to the next release item.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| One item per finding, or one item with 36 phases | An item per finding | The request asks for a roadmap item per issue | The house default for a review, one item with a phase per finding |
| Factory type | `Func<ProfileEditorViewModel>` | The container and the tests both write it in one line | A named factory interface with one method |
