# CODE-REVIEW-3528 — [Medium] Runners for the pages' runs

**Status:** TODO
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-3528-page-runners`, cut from the run-branch tip.
**Run:** review/2026-12-31-solution-review-fixes

## Objective

A page's view model holds the page; what a run does lives in a service of its own.

## Finding

`SOLID-01`, severity **Medium**, in [the review of 2026-12-31](../review/2026-12-31-solution.md), which gives the
full reasoning and the recommended fix. Locations at `64a19f5`:

- `src/Enigma.Backup.Desktop/ViewModels/BackupPageViewModel.cs:55-61`
- `src/Enigma.Backup.Desktop/ViewModels/ProfilesPageViewModel.cs:51-57`
- `src/Enigma.Backup.Desktop/ViewModels/VerifyRestorePageViewModel.cs:36-41`

## Context & constraints

- No view model names Avalonia, and a run always ends in `RunCoordinator`'s `finally`.
- Passwords stay parameters.
- Behaviour does not change.

## Steps

1. `Desktop/Services/`: `BackupRunner`, `RestoreRunner`, `VerificationRunner`, each owning its Core service, its question handlers, its password prompt and the coordinator call.
2. `BackupPageViewModel` and `VerifyRestorePageViewModel` take the runners; `ProfilesPageViewModel` hands its import, export and delete to a `ProfileOperations` service.
3. Registered in `AddEnigmaBackupDesktop`; tests of the runs move to the runners.

## Acceptance criteria

- No page view model takes five services or more.
- The end-to-end tests pass unchanged.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- New behaviour.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Interfaces for the runners | No | They have one implementation, and tests already replace what is below them | `IBackupRunner` and so on |
