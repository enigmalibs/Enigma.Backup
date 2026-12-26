# CODE-REVIEW-78F2 — [Low] Async zip calls

**Status:** DONE
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-78f2-async-zip`, cut from the run-branch tip.
**Run:** review/2026-12-26-solution-review-fixes

## Objective

The zip is written and read with asynchronous calls end to end.

## Finding

`ASYNC-03`, severity **Low**, in [the review of 2026-12-26](../review/2026-12-26-solution.md), which
gives the full reasoning and the recommended fix. Locations at `be2c381`:

- `src/Enigma.Backup.Core/Archiving/ZipEntryWriter.cs:65`
- `src/Enigma.Backup.Core/Archiving/ZipEntryWriter.cs:80`
- `src/Enigma.Backup.Core/Archiving/ZipEntryWriter.cs:91`
- `src/Enigma.Backup.Core/Restoring/RestoreService.cs:267`
- `src/Enigma.Backup.Core/Restoring/RestoreService.cs:288`

## Context & constraints

- `net10.0` has `ZipArchive.CreateAsync`, `ZipArchiveEntry.OpenAsync` and `DisposeAsync`; the comment
  that says otherwise is stale.

## Steps

1. Use them in `ZipEntryWriter` and in the restore; drop the comment.
2. Keep `HashingWriteStream.CanSeek` false.
3. The zip tests must pass, including the ones that open the archive with another reader.

## Acceptance criteria

- No synchronous `ZipArchive` call remains on the pipeline.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- The tar side.
- Release notes and the version: 1.6.0 is tagged, so both belong to the next release item.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| One item per finding, or one item with 36 phases | An item per finding | The request asks for a roadmap item per issue | The house default for a review, one item with a phase per finding |
| Creation of the writer | An asynchronous factory if the constructor needs it | A constructor cannot await | Lazy creation at the first entry |
