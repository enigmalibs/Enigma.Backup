# CODE-REVIEW-2FC3 — [Medium] Name the side that failed

**Status:** DONE
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-2fc3-name-failing-side`, cut from the run-branch tip.
**Run:** review/2026-12-26-solution-review-fixes

## Objective

A backup that cannot write its archive says so, instead of blaming the input file in flight.

## Finding

`EXC-02`, severity **Medium**, in [the review of 2026-12-26](../review/2026-12-26-solution.md), which
gives the full reasoning and the recommended fix. Locations at `be2c381`:

- `src/Enigma.Backup.Core/Backups/BackupService.cs:248-253`

## Context & constraints

- `BackupService` turns every `IOException` out of `WriteFileAsync` into "'<source>' became unreadable
  while it was being archived".
- `FixedLengthReadStream` is where a source read is known to be one.

## Steps

1. `FixedLengthReadStream` marks a failed source read.
2. `BackupService` says "became unreadable" only for that; any other I/O failure becomes "the archive
   '<output>' could not be written", with the original as inner exception.
3. Tests: a source that fails mid-read, a destination that fails mid-write.

## Acceptance criteria

- Each failure names its own side, and keeps the original exception.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- Retrying a failed write.
- Release notes and the version: 1.6.0 is tagged, so both belong to the next release item.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| One item per finding, or one item with 36 phases | An item per finding | The request asks for a roadmap item per issue | The house default for a review, one item with a phase per finding |
| How the source side is marked | An internal exception type thrown by the stream | It travels through the tar and zip writers unchanged | A flag polled after the failure |
