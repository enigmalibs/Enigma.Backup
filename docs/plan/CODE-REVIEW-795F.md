# CODE-REVIEW-795F — [Critical] Restore every name archived

**Status:** TODO
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-795f-restore-every-name`, cut from the run-branch tip.
**Run:** review/2026-12-31-solution-review-fixes

## Objective

Whatever name the backup archives, the restore on the same system writes back; a name this system cannot hold costs one entry, never the restore.

## Finding

`EXC-01`, severity **Critical**, in [the review of 2026-12-31](../review/2026-12-31-solution.md), which gives the
full reasoning and the recommended fix. Locations at `64a19f5`:

- `src/Enigma.Backup.Core/Scanning/InputScanner.cs:238`
- `src/Enigma.Backup.Core/Scanning/PatternInputWalk.cs:171`
- `src/Enigma.Backup.Core/Scanning/ScanState.cs:94-103`
- `src/Enigma.Backup.Core/Archiving/ArchiveEntryPath.cs:52-60`
- `src/Enigma.Backup.Core/Restoring/RestoreService.cs:217-220, 280-283`

## Context & constraints

- **Reproduced** through the real pipeline: `bb\c.txt` is archived and its restore stops at it, tar and zip alike.
- **Wider than the finding:** a name holding a newline makes a tar whose PAX header .NET's `TarReader` refuses (`The extended header contains invalid records`), so nothing from that entry on can be read. The same entry with a GNU header is read back by .NET and by GNU tar, alone or among PAX entries.
- The `GetFullPath` + `IsSameOrUnder` check stays the defence against escaping the destination.

## Steps

1. `ArchiveEntryPath.TryResolve`: refuse a backslash only where it separates (Windows); keep refusing `:` there.
2. `RestoreService`: a refused name becomes a `SkippedEntry` with its reason, in tar and in zip; the restore goes on.
3. `TarEntryWriter`: an entry whose name holds a newline gets a GNU header; every other entry stays PAX.
4. New `ScanWarningKind.NameNotPortable`: one warning per scan with the count and the first path, for names below the top level that Windows cannot hold. Not raised on Windows.
5. Tests: backslash, colon, newline (file and folder) round trips; `..` entries skipped with nothing written outside; the warning.

## Acceptance criteria

- A tree with backslash, colon and newline names comes back whole on Linux from every format.
- An archive with a `../` entry writes nothing outside the destination, lists the entry as skipped and restores the rest.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- Reading a newline entry out of an archive an earlier version wrote: `TarReader` cannot, and a PAX parser of our own is not worth it. Stock `tar` can, once decrypted. Said in the release notes.
- Renaming entries for Windows on restore.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Skip or refuse a `..` entry | Skip and list it | Nothing is written outside either way, and one hostile name should not hold the other files hostage | Keep ending the restore for `..` only |
| How the newline is archived | GNU header for that entry | Both .NET and GNU tar read it back exactly | Rename the file in the archive; GNU headers throughout (loses sub-second dates) |
| One Windows warning per file, or one in all | One, with a count | Names with a colon are common on Linux and would flood the summary | One per file |
