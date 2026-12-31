# CODE-REVIEW-9701 — [Medium] Padded file is not a success

**Status:** DONE
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-9701-content-warnings`, cut from the run-branch tip.
**Run:** review/2026-12-31-solution-review-fixes

## Objective

A backup whose contents are not what the user expects does not end under a green headline.

## Finding

`EXC-08`, severity **Medium**, in [the review of 2026-12-31](../review/2026-12-31-solution.md), which gives the
full reasoning and the recommended fix. Locations at `64a19f5`:

- `src/Enigma.Backup.Desktop/ViewModels/RunSummary.cs:81-88`
- `src/Enigma.Backup.Core/Backups/BackupService.cs:302-308`
- `src/Enigma.Backup.Desktop/Views/RunView.axaml:132-143`

## Context & constraints

- Not every warning is about content: a merged input or a sanitized name still ends in success.

## Steps

1. `RunSummary.FromBackup`: `Warning` for `SourceShrankWhileReading`, `SourceGrewWhileReading`, `PatternMatchedNothing` and `SpecialFileSkipped`, with a headline that says so.
2. The warnings heading takes the skipped heading's brush.
3. Tests: a theory over every warning kind, so a new one has to be classified.

## Acceptance criteria

- Each of the kinds above gives a `Warning` summary; the others alone give `Success`.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- The restore's warnings (dates, permissions), which are not about content.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Where the classification lives | In Core, on the warning kinds | A command line needs the same answer for its exit code | In `RunSummary` |
