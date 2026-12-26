# CODE-REVIEW-1454 — [Medium] Delete only our own archive

**Status:** TODO
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-1454-delete-own-archive`, cut from the run-branch tip.
**Run:** review/2026-12-26-solution-review-fixes

## Objective

The failure cleanup never deletes an archive this run did not create.

## Finding

`EXC-03`, severity **Medium**, in [the review of 2026-12-26](../review/2026-12-26-solution.md), which
gives the full reasoning and the recommended fix. Locations at `be2c381`:

- `src/Enigma.Backup.Core/Backups/BackupService.cs:126-133`
- `src/Enigma.Backup.Core/Backups/BackupService.cs:169`

## Context & constraints

- The free name is resolved with `File.Exists`, and opened later with `FileMode.CreateNew`; a bare
  `catch` then deletes the path whoever owns it.

## Steps

1. Open the output first, and take the next free name when `CreateNew` finds the name taken.
2. Delete the archive and its sidecar only once this run has created them.
3. Tests: a name taken between resolving and opening leaves the other file intact and the backup
   succeeds under the next name.

## Acceptance criteria

- A name taken by another process is neither deleted nor overwritten.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- Locking between two instances of the app.
- Release notes and the version: 1.6.0 is tagged, so both belong to the next release item.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| One item per finding, or one item with 36 phases | An item per finding | The request asks for a roadmap item per issue | The house default for a review, one item with a phase per finding |
| On a collision | Take the next free name | It is what `ResolveFreePath` already does for a name it sees | Failing the run |
