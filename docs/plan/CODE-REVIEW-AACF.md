# CODE-REVIEW-AACF — [Low] Archives start private

**Status:** TODO
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-aacf-private-archives`, cut from the run-branch tip.
**Run:** review/2026-12-31-solution-review-fixes

## Objective

On Linux only its owner can read a new archive.

## Finding

`SEC-02`, severity **Low**, in [the review of 2026-12-31](../review/2026-12-31-solution.md), which gives the
full reasoning and the recommended fix. Locations at `64a19f5`:

- `src/Enigma.Backup.Core/Backups/BackupService.cs:179-186`

## Context & constraints

- `EntryRestorer` does the same for its temporary files.
- A drive without modes ignores it.

## Steps

1. `UnixCreateMode = UserRead | UserWrite` on the archive's stream outside Windows.
2. Test: the mode of a new archive, during the run and after.

## Acceptance criteria

- A new archive has mode 600, whatever the umask.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- The checksum file, which holds nothing private.
- Archives that exist already.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Plain archives only, or all | All | One rule, and an encrypted archive is no less the owner's | Unencrypted ones only |
