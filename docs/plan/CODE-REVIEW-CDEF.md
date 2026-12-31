# CODE-REVIEW-CDEF — [High] Pre-1970 dates in a tar

**Status:** DONE
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-cdef-pre-1970-dates`, cut from the run-branch tip.
**Run:** review/2026-12-31-solution-review-fixes

## Objective

A file or folder dated before 1970 is archived and restored with its date, and a test says so.

## Finding

`EXC-04`, severity **High**, in [the review of 2026-12-31](../review/2026-12-31-solution.md), which gives the
full reasoning and the recommended fix. Locations at `64a19f5`:

- `src/Enigma.Backup.Core/Archiving/TarEntryWriter.cs:57-60, 72-76`
- `src/Enigma.Backup.Core/Backups/BackupService.cs:131-151`

## Context & constraints

- **Not reproduced.** The finding rests on the reference documentation of `TarEntry.ModificationTime`, which announces an `ArgumentOutOfRangeException` before the Unix epoch. On .NET 10.0.3 the setter takes 1601, 1965 and 9999 alike, and a file and a folder dated 1965 come back from a real backup with that date.
- The recommended clamp would therefore replace a right date with a wrong one.

## Steps

1. Tests: files and folders dated 1965 and 1601 round trip through `.tar.zst` and `.tar.gz` with their dates; a zip clamps to 1980, as its format demands.
2. Correct the finding where it is recorded: a footnote in the roadmap, not an edit of the report.

## Acceptance criteria

- The tests pass on the unchanged code and would fail if a later runtime did what its documentation says.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- Any change to `TarEntryWriter`.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Clamp anyway, as recommended | No | It would lose correct dates to prevent an error that does not happen | Clamp and warn; catch `ArgumentOutOfRangeException` and clamp only then |
| Abandon the item, or build it | Build it, as tests | The behaviour contradicts the documentation, which is exactly what a test should hold in place | `ABANDONED` with a footnote |
