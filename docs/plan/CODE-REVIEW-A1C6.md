# CODE-REVIEW-A1C6 — [High] Skip or retry a failed entry

**Status:** DONE
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-a1c6-restore-entry-errors`, cut from the run-branch tip.
**Run:** review/2026-12-31-solution-review-fixes

## Objective

An entry that cannot be written is a question (Skip, Retry, Abort), as it is for a backup, and not the end of the restore.

## Finding

`EXC-02`, severity **High**, in [the review of 2026-12-31](../review/2026-12-31-solution.md), which gives the
full reasoning and the recommended fix. Locations at `64a19f5`:

- `src/Enigma.Backup.Core/Restoring/EntryRestorer.cs:21, 46-50, 98-119`
- `src/Enigma.Backup.Core/Restoring/RestoreService.cs:226-234, 289-298`

## Context & constraints

- An entry's data can be read once only, so a Retry has to go on from what is already written.
- Failures of the archive itself (damaged, wrong password, unreadable file) stay fatal: only what touches the destination is asked about.
- Dialogs take turns on the question host; the run dialog stays below it.

## Steps

1. Core: `IRestoreErrorHandler`, `RestoreError` (path, archive path, message, cause), `RestoreErrorDecision` and `RestoreErrorAction` (Skip, Retry, Abort, apply to all), and `RestoreErrorPolicy`, mirroring the backup's.
2. `IRestoreService.RestoreAsync` takes the handler after the conflict handler.
3. `EntryRestorer`: creating a folder, opening the temporary file, writing a block and moving into place each go through the policy. A failed write is retried from the last good position.
4. Skip deletes the temporary file, lists the entry with its reason and goes on; Abort ends as a conflict's Abort does, keeping what is restored.
5. Desktop: the error dialog serves both, with the restore's own words; a handler beside the existing two.
6. Tests: folder in the way, locked folder, full disk mid-file with Skip and with Retry, apply to all, Abort, a damaged archive still fatal.

## Acceptance criteria

- One unwritable entry leaves every other entry restored when it is skipped.
- A full disk followed by Retry gives a byte-identical file.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- Renaming an entry the destination cannot hold.
- Making the restorer injectable (SOLID-03).

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Reuse `IBackupErrorHandler` or a type of its own | Its own types | The backup's kinds and words are about reading; the conflict handler set the pattern | Share the backup's interface |
| Sticky Retry | Never, as for the backup | A permanent failure would loop | Allow it |
| What Abort returns | `RestoreOutcome.Aborted` | It is what Abort on a conflict means already | Throw, as the backup does |
