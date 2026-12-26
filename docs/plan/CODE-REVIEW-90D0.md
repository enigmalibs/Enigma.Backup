# CODE-REVIEW-90D0 — [Medium] Virtualise the outcome lists

**Status:** DONE
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-90d0-virtualise-outcome`, cut from the run-branch tip.
**Run:** review/2026-12-26-solution-review-fixes

## Objective

An outcome with thousands of entries opens at once.

## Finding

`PERF-03`, severity **Medium**, in [the review of 2026-12-26](../review/2026-12-26-solution.md), which
gives the full reasoning and the recommended fix. Locations at `be2c381`:

- `src/Enigma.Backup.Desktop/Views/RunView.axaml:102-108`
- `src/Enigma.Backup.Desktop/Views/RunView.axaml:113-119`

## Context & constraints

- `RunView` shows Skipped and Warnings in `ItemsControl`s inside a `StackPanel`; every entry is
  realised.

## Steps

1. Show both in a virtualising `ListBox` with a bounded height and no selection chrome.
2. Keep the text readable: wrapped, and still possible to copy.
3. Check in the real app with several thousand entries.

## Acceptance criteria

- Only the visible entries are realised.
- A short list looks as it does today.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- The Details figures, which are few.
- Release notes and the version: 1.6.0 is tagged, so both belong to the next release item.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| One item per finding, or one item with 36 phases | An item per finding | The request asks for a roadmap item per issue | The house default for a review, one item with a phase per finding |
| Virtualise or cap | Virtualise | Nothing left out of a backup may be hidden | "and N more" |
