# CODE-REVIEW-E70E — [Low] Observe discarded HideAsync

**Status:** TODO
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-e70e-observe-hideasync`, cut from the run-branch tip.
**Run:** review/2026-12-26-solution-review-fixes

## Objective

A failure to close a dialog is reported when it happens.

## Finding

`ASYNC-01`, severity **Low**, in [the review of 2026-12-26](../review/2026-12-26-solution.md), which
gives the full reasoning and the recommended fix. Locations at `be2c381`:

- `src/Enigma.Backup.Desktop/Services/DialogService.cs:363`
- `src/Enigma.Backup.Desktop/Services/DialogService.cs:392`
- `src/Enigma.Backup.Desktop/Services/RunDialog.cs:126`
- `src/Enigma.Backup.Desktop/Views/StartupErrorWindow.axaml.cs:57`

## Context & constraints

- Four `_ = …HideAsync()` calls discard their task.

## Steps

1. A helper that observes a discarded task and hands its fault to `UnhandledExceptionHooks.Report`.
2. Use it at the four sites. Test it with a faulted, a cancelled and a completed task.

## Acceptance criteria

- No discarded `HideAsync` remains.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- Other deliberate discards.
- Release notes and the version: 1.6.0 is tagged, so both belong to the next release item.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| One item per finding, or one item with 36 phases | An item per finding | The request asks for a roadmap item per issue | The house default for a review, one item with a phase per finding |
| Shape | A C# 14 extension member on `Task` | House form for a helper on a framework type | A static method |
