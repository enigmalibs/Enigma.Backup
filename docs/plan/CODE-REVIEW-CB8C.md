# CODE-REVIEW-CB8C — [Low] Restored files start private

**Status:** DONE
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-cb8c-private-restore`, cut from the run-branch tip.
**Run:** review/2026-12-26-solution-review-fixes

## Objective

A private file is never readable by others while it is being restored.

## Finding

`SEC-02`, severity **Low**, in [the review of 2026-12-26](../review/2026-12-26-solution.md), which gives
the full reasoning and the recommended fix. Locations at `be2c381`:

- `src/Enigma.Backup.Core/Restoring/RestoreService.cs:360-378`

## Context & constraints

- A restored file has the process's default mode until its content is written. EXC-01 gives it a
  temporary name first.

## Steps

1. Create the temporary file with `UnixCreateMode = UserRead | UserWrite`, and widen it at the end.
2. A file whose archive carries no mode (a zip) gets the mode it would have had.
3. Tests on Unix: the mode during the write, and after it for tar and zip.

## Acceptance criteria

- During the write only the owner can read the file.
- The final mode is that of today.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- Directories.
- Release notes and the version: 1.6.0 is tagged, so both belong to the next release item.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| One item per finding, or one item with 36 phases | An item per finding | The request asks for a roadmap item per issue | The house default for a review, one item with a phase per finding |
| Zip entries, which carry no mode | The default mode under the umask | It is what a zip restore gives today | Leaving them at 0600 |
