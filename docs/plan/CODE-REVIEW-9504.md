# CODE-REVIEW-9504 — [Low] No raw exception messages shown

**Status:** TODO
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-9504-app-worded-errors`, cut from the run-branch tip.
**Run:** review/2026-12-26-solution-review-fixes

## Objective

The user reads the app's own sentences, not the runtime's.

## Finding

`EXC-05`, severity **Low**, in [the review of 2026-12-26](../review/2026-12-26-solution.md), which gives
the full reasoning and the recommended fix. Locations at `be2c381`:

- `src/Enigma.Backup.Desktop/ViewModels/RunCoordinator.cs:113`
- `src/Enigma.Backup.Desktop/ViewModels/ProfilesPageViewModel.cs:417`
- `src/Enigma.Backup.Desktop/ViewModels/ProfileCatalog.cs:89`
- `src/Enigma.Backup.Desktop/ViewModels/ProfileCatalog.cs:98`

## Context & constraints

- Core's domain exceptions are written to be read; `IOException` and the like are not.

## Steps

1. One helper that gives the exception's message for Core's domain exceptions and an app sentence for
   the rest.
2. Use it at the four sites; the detail stays in the log.
3. Tests for both sides.

## Acceptance criteria

- No message of a runtime exception reaches a dialog at the four sites.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- The safety net's dialog, whose details are for a bug report.
- Release notes and the version: 1.6.0 is tagged, so both belong to the next release item.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| One item per finding, or one item with 36 phases | An item per finding | The request asks for a roadmap item per issue | The house default for a review, one item with a phase per finding |
| Core exceptions wrapping a runtime message | Shown as they are | Core worded them | Rewording Core |
