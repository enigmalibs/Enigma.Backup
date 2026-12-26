# CODE-REVIEW-7262 — [High] Runs off the UI thread

**Status:** DONE
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-7262-runs-off-ui-thread`, cut from the run-branch tip.
**Run:** review/2026-12-26-solution-review-fixes

## Objective

The window stays responsive, and Cancel stays reachable, from the first moment of a run.

## Finding

`PERF-01`, severity **High**, in [the review of 2026-12-26](../review/2026-12-26-solution.md), which
gives the full reasoning and the recommended fix. Locations at `be2c381`:

- `src/Enigma.Backup.Desktop/ViewModels/RunCoordinator.cs:96`
- `src/Enigma.Backup.Desktop/ViewModels/BackupPageViewModel.cs:402`
- `src/Enigma.Backup.Core/Backups/BackupService.cs:104`
- `src/Enigma.Backup.Core/Scanning/InputScanner.cs:522`

## Context & constraints

- `InputScanner.ScanAsync` completes synchronously, so the whole scan runs on the thread that pressed
  Back up.
- The three operations reach the UI only through `DispatchedProgress` and `IDialogService`, which both
  marshal through `IUiDispatcher`.

## Steps

1. `RunCoordinator.RunAsync` awaits `Task.Run(() => operation(run, token), token)`.
2. Tests: a `RunCoordinatorTests` case that the operation is not on the calling thread; existing tests
   adjusted only where they relied on the inline call.
3. Check in the real app that the dialog is painted during a scan.

## Acceptance criteria

- The operation never runs on the thread that called `RunAsync`.
- `run.Finish` still runs on the calling context, whatever the outcome.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- Making `InputScanner` itself asynchronous.
- Release notes and the version: 1.6.0 is tagged, so both belong to the next release item.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| One item per finding, or one item with 36 phases | An item per finding | The request asks for a roadmap item per issue | The house default for a review, one item with a phase per finding |
| Where to leave the UI thread | Once, in `RunCoordinator` | Every run passes there; Core stays free of thread policy | `Task.Run` inside `BackupService`, or at each page |
