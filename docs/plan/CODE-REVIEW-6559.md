# CODE-REVIEW-6559 — [Low] async void handlers delegate

**Status:** TODO
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-6559-async-void-handlers`, cut from the run-branch tip.
**Run:** review/2026-12-26-solution-review-fixes

## Objective

The two `async void` handlers hold no logic, and a failure in either is handled.

## Finding

`ASYNC-02`, severity **Low**, in [the review of 2026-12-26](../review/2026-12-26-solution.md), which
gives the full reasoning and the recommended fix. Locations at `be2c381`:

- `src/Enigma.Backup.Desktop/Views/StartupErrorWindow.axaml.cs:45`
- `src/Enigma.Backup.Desktop/Views/UnhandledErrorDialog.axaml.cs:46`
- `src/Enigma.Backup.Desktop/Views/StartupErrorWindow.axaml.cs:71`
- `src/Enigma.Backup.Desktop/Views/UnhandledErrorDialog.axaml.cs:50`
- `src/Enigma.Backup.Desktop/Services/ShellLauncher.cs:74`

## Context & constraints

- `StartupErrorWindow.OnOpened` and `UnhandledErrorDialog.OnCopyDetailsClick` do the work themselves;
  three awaits use `ConfigureAwait(true)`.

## Steps

1. Each handler calls a private `…Async` method with its own `try`/`catch`; the startup window closes
   when it cannot show its dialog.
2. Remove the three `ConfigureAwait(true)`.

## Acceptance criteria

- No `ConfigureAwait` remains in the Desktop.
- A failing clipboard does not reach the dispatcher.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- Synchronous handlers.
- Release notes and the version: 1.6.0 is tagged, so both belong to the next release item.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| One item per finding, or one item with 36 phases | An item per finding | The request asks for a roadmap item per issue | The house default for a review, one item with a phase per finding |
| Where a clipboard failure goes | Traced, not shown | The dialog is itself the error dialog | A second dialog |
