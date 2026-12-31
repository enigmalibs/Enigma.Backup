# CODE-REVIEW-5A28 — [High] Archive regular files only

**Status:** DONE
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-5a28-regular-files-only`, cut from the run-branch tip.
**Run:** review/2026-12-31-solution-review-fixes

## Objective

A named pipe, socket or device is left out with a warning instead of hanging the run, and a followed file link is said to have been followed.

## Finding

`EXC-05`, severity **High**, in [the review of 2026-12-31](../review/2026-12-31-solution.md), which gives the
full reasoning and the recommended fix. Locations at `64a19f5`:

- `src/Enigma.Backup.Core/Scanning/InputScanner.cs:167-170, 249-252`
- `src/Enigma.Backup.Core/Scanning/PatternInputWalk.cs:183-190`
- `src/Enigma.Backup.Core/Backups/BackupService.cs:293, 343-345`

## Context & constraints

- **Confirmed:** to .NET a pipe is a `FileInfo` with `Attributes = Normal` and length 0; `statx` tells it apart, and follows links when asked to.
- The file may be replaced between the scan and the read, so the question is asked again before opening.
- Windows has no such entries in a file system.

## Steps

1. `Scanning/FileTypes` (internal): the type behind a path through `statx` on Linux; unknown, treated as regular, where that call does not exist.
2. `ScanState`: one place decides about a file entry, for the scanner and the pattern walk. New kinds `SpecialFileSkipped` (one warning each) and `FileLinkFollowed` (one in all, with a count).
3. `BackupService.OpenSourceAsync`: refuse what is no longer a regular file, through the error handler, before opening it.
4. Tests, with a pipe made by `mkfifo`: as a child, as an input, matched by a pattern, behind a link, and put in place after the scan.

## Acceptance criteria

- A tree holding a pipe is backed up to the end, without the pipe and with a warning.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- Archiving links as links.
- macOS, which no release targets.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| `statx` or a non-blocking open | `statx` | It answers without opening anything: opening a device can have effects | `O_NONBLOCK` and refusing what cannot seek |
| One warning per special file | Yes | They are rare and each is something left out | A count only |
