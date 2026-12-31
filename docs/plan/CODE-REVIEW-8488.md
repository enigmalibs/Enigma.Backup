# CODE-REVIEW-8488 — [High] Archive on disk before success

**Status:** DONE
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-8488-archive-on-disk`, cut from the run-branch tip.
**Run:** review/2026-12-31-solution-review-fixes

## Objective

"Backed up" means the archive and its checksum are on the disk, and an archive's real name always means a finished archive.

## Finding

`EXC-06`, severity **High**, in [the review of 2026-12-31](../review/2026-12-31-solution.md), which gives the
full reasoning and the recommended fix. Locations at `64a19f5`:

- `src/Enigma.Backup.Core/Backups/BackupService.cs:112-116, 128-129, 258-262`
- `src/Enigma.Backup.Core/Archiving/Sha256Sidecar.cs:40`

## Context & constraints

- `FlushAsync` stops at the operating system; only `Flush(flushToDisk: true)` reaches the device. It can take minutes on a slow drive and cannot be cancelled.
- Two runs may want the same name at once (`RunAsync_SeveralAtOnceUnderOneName…`).
- A rename leaves the bytes alone, so the checksum still holds; the sidecar names the final file.

## Steps

1. Write to `<archive>.partial`, created exclusively; a name counts as taken when either the archive or its partial exists, checked again once the partial is ours.
2. After the last layer: flush to the device, close, rename, then write the sidecar through a stream flushed the same way.
3. `BackupPhase.Finishing`, reported before the flush; the run dialog says it is writing the rest to the disk.
4. Failures and cancellations delete the partial, and say where it is when they cannot.
5. Tests: only a `.partial` exists during the run, none after; the concurrent-name test; leftovers.

## Acceptance criteria

- At no moment does the final name hold an unfinished archive.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- Flushing the folder's own entry: .NET offers no way, and the flushed sidecar, written after the rename in the same folder, carries it on the usual journaling file systems.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Sidecar before or after the rename | After | A crash in between leaves a whole archive without a checksum, not a checksum without an archive | Before |
| What a crash leaves | The `.partial`, never cleaned up by a later run | It may be another run's, still being written | Deleting old partials |
