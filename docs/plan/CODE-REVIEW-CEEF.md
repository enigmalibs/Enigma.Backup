# CODE-REVIEW-CEEF — [Low] Injected restore file system

**Status:** DONE
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-ceef-restore-file-system`, cut from the run-branch tip.
**Run:** review/2026-12-31-solution-review-fixes

## Objective

A test can make any step of writing a restored file fail, on every platform.

## Finding

`SOLID-03`, severity **Low**, in [the review of 2026-12-31](../review/2026-12-31-solution.md), which gives the
full reasoning and the recommended fix. Locations at `64a19f5`:

- `src/Enigma.Backup.Core/Restoring/EntryRestorer.cs:14`
- `src/Enigma.Backup.Core/Scanning/PatternInputWalk.cs:14`
- `src/Enigma.Backup.Core/Archiving/UnixPermissions.cs:16`
- `src/Enigma.Backup.Core/Archiving/Sha256Sidecar.cs:18`
- `src/Enigma.Backup.Core/Archiving/ArchiveNaming.cs:17`

## Context & constraints

- `RestoreService` is public, so its constructor cannot take an internal type; there is no `InternalsVisibleTo`.

## Steps

1. Public `IRestoreFileSystem` (create a folder, create a file, move into place, delete, stamp) with one implementation, registered in `AddEnigmaBackupCore`; `EntryRestorer` becomes the per-restore worker that uses it.
2. Tests with a failing one: the move, the stamp, the deletion of a leftover; the locked-folder and full-disk tests stay, against the real thing.

## Acceptance criteria

- The failure paths of EXC-02 are covered without breaking a real file system.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- The four other static classes, as the finding says.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| What is injected | What touches the disk, not the restorer | The restorer is the logic under test; replacing it would test nothing | `EntryRestorer` itself, as the finding words it |
