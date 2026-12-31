# CODE-REVIEW-C384 — [Medium] Ask about a mid-file read error

**Status:** DONE
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-c384-mid-file-read-error`, cut from the run-branch tip.
**Run:** review/2026-12-31-solution-review-fixes

## Objective

One unreadable sector costs one file, not the backup.

## Finding

`EXC-07`, severity **Medium**, in [the review of 2026-12-31](../review/2026-12-31-solution.md), which gives the
full reasoning and the recommended fix. Locations at `64a19f5`:

- `src/Enigma.Backup.Core/Backups/BackupService.cs:296-300`
- `src/Enigma.Backup.Core/Archiving/FixedLengthReadStream.cs:100-107, 129-138`

## Context & constraints

- The entry's header, with its size, is in the archive before its data: a skipped rest has to be filled.
- After a drive comes back, the old handle is still dead.

## Steps

1. `FixedLengthReadStream`: on a failed read, ask. Retry opens the source again and goes on from the same position; Skip fills the entry with zeros; Abort ends the run.
2. A file skipped this way is listed in `Skipped` with a reason that says the archive holds a damaged copy, and is not counted as archived.
3. The first read of a replaced source that is shorter follows the existing padding rule.
4. Tests on Linux with a broken descriptor: Skip, Retry, Abort, apply to all; tar and zip; the archive restores whole.

## Acceptance criteria

- With Skip, every other file of the run is restorable, and the damaged one is named.
- With Retry, the file is byte-identical.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- Leaving the damaged copy out of the archive, which a streamed format cannot do.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Zeros, or the part that was read | Both: what was read, then zeros | The part before the bad sector may be worth having | Zeros throughout |
