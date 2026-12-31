# CODE-REVIEW-7DA3 — [Medium] Log what a run left out

**Status:** DONE
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-7da3-log-left-out`, cut from the run-branch tip.
**Run:** review/2026-12-31-solution-review-fixes

## Objective

The log answers "which files are not in last night's backup?".

## Finding

`LOG-01`, severity **Medium**, in [the review of 2026-12-31](../review/2026-12-31-solution.md), which gives the
full reasoning and the recommended fix. Locations at `64a19f5`:

- `src/Enigma.Backup.Desktop/ViewModels/RunCoordinator.cs:110`

## Context & constraints

- The log file is the only record of a run that outlives the app, and it is bounded: five files of 1 MiB.
- Paths are logged already; passwords never are.

## Steps

1. After a run: one `Information` line with the headline, the archive and the counts, then each skipped entry and each warning at `Warning`, at most 100 of each, then "…and N more".
2. Tests with a recording logger: counts, entries, the cap.

## Acceptance criteria

- Every entry the dialog lists is in the log, up to the cap.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- Logging every archived file.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| The cap | 100 per list | A failing disk can skip thousands, and one run must not push every other out of the log | No cap; 20 |
