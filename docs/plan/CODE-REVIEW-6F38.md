# CODE-REVIEW-6F38 — [Low] Unused prefix in MainWindow

**Status:** TODO
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-6f38-unused-prefix`, cut from the run-branch tip.
**Run:** review/2026-12-26-solution-review-fixes

## Objective

`MainWindow.axaml` declares only what it uses.

## Finding

`XAML-06`, severity **Low**, in [the review of 2026-12-26](../review/2026-12-26-solution.md), which
gives the full reasoning and the recommended fix. Locations at `be2c381`:

- `src/Enigma.Backup.Desktop/Views/MainWindow.axaml:3`

## Context & constraints

- `xmlns:ei` is unused at the time of the review.

## Steps

1. Remove it, after checking that no earlier item of this run has started using it.

## Acceptance criteria

- Every prefix declared in `MainWindow.axaml` is used.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- Other files, which the review found in order.
- Release notes and the version: 1.6.0 is tagged, so both belong to the next release item.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| One item per finding, or one item with 36 phases | An item per finding | The request asks for a roadmap item per issue | The house default for a review, one item with a phase per finding |
| If an earlier item uses it | Keep it and record why | The finding is about an unused declaration | Removing it regardless |
