# CODE-REVIEW-C042 — [Medium] Test the dialog plumbing

**Status:** DONE
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-c042-dialog-plumbing-tests`, cut from the run-branch tip.
**Run:** review/2026-12-26-solution-review-fixes

## Objective

"The dialogs take turns" and "a run dialog reopens while the run is going" are covered by tests.

## Finding

`TEST-02`, severity **Medium**, in [the review of 2026-12-26](../review/2026-12-26-solution.md), which
gives the full reasoning and the recommended fix. Locations at `be2c381`:

- `src/Enigma.Backup.Desktop/Services/DialogService.cs:318-331`
- `src/Enigma.Backup.Desktop/Services/RunDialog.cs:130-140`

## Context & constraints

- Both rules live in classes that name Avalonia controls, so the headless tests replace them with fakes.
- `UnhandledErrorPolicy` is the model: plain and tested, with a thin Avalonia shell.

## Steps

1. Move the one-slot gate out of `DialogService` into a class without Avalonia types.
2. Move the decision `RunDialog` takes when its host closes into another.
3. Test both: turns in order, cancelled while waiting, released after a failure; reopened while running,
   released once over.
4. `DialogService` and `RunDialog` keep only the control calls.

## Acceptance criteria

- Both rules fail a test when broken.
- The dialogs behave as before in the real app.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- Headless Avalonia tests.
- Release notes and the version: 1.6.0 is tagged, so both belong to the next release item.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| One item per finding, or one item with 36 phases | An item per finding | The request asks for a roadmap item per issue | The house default for a review, one item with a phase per finding |
| Where the classes live | `Desktop/Services/`, internal | They are parts of those services | A new folder |
