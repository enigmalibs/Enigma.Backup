# CODE-REVIEW-B8A6 — [High] Restore writes whole files only

**Status:** DONE
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-b8a6-whole-file-restore`, cut from the run-branch tip.
**Run:** review/2026-12-26-solution-review-fixes

## Objective

A restore that fails or is cancelled part-way through a file never leaves a truncated file under the
real name, and never destroys the file it was replacing.

## Finding

`EXC-01`, severity **High**, in [the review of 2026-12-26](../review/2026-12-26-solution.md), which
gives the full reasoning and the recommended fix. Locations at `be2c381`:

- `src/Enigma.Backup.Core/Restoring/RestoreService.cs:360-375`
- `src/Enigma.Backup.Desktop/ViewModels/RunSummary.cs:182-186`

## Context & constraints

- `RestoreService` opens each destination with `FileMode.Create` and fills it in place; the timestamp
  and the mode are applied afterwards.
- `RunSummary` says only "The restore was cancelled."; the finding asks that the outcome and the disk
  agree.
- The restore stays single-pass: an entry is written once, under a temporary name in the same folder,
  then renamed.

## Steps

1. Write each entry to a new sibling temporary file (`.<name>.<random>.tmp` in the destination folder,
   `FileMode.CreateNew`).
2. Apply the timestamp and the mode to the temporary file, then `File.Move(temporary, destination,
   overwrite: true)`.
3. Delete the temporary file when anything before the move failed or was cancelled; that deletion never
   hides the original failure.
4. Count the file and its bytes only once it is in place.
5. Tests: cancelled mid-file over an existing file, cancelled mid-file with no existing file, a
   truncated archive, and an overwrite that succeeds.
6. Docs: the "no temp files" wording in `CLAUDE.md` gains the restore's per-entry temporary name.

## Acceptance criteria

- A restore cancelled or failing mid-file leaves the previous file byte for byte as it was, and no
  temporary file.
- A successful overwrite still carries the archived timestamp and mode.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- The restrictive creation mode (SEC-02) and the split of `RestoreService` (STYLE-02), which have items
  of their own.
- Release notes and the version: 1.6.0 is tagged, so both belong to the next release item.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| One item per finding, or one item with 36 phases | An item per finding | The request asks for a roadmap item per issue | The house default for a review, one item with a phase per finding |
| Temporary name | Hidden sibling with a random part | Same volume, so the move is a rename; the random part cannot collide with an entry | A fixed `.tmp` suffix; the system temporary folder |
| Wording of the cancelled outcome | Unchanged for the headline | Once no file can be half-written, the sentence is true | A longer sentence listing what was restored |
