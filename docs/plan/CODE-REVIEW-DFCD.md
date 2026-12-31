# CODE-REVIEW-DFCD — [High] Cut gzip never looks complete

**Status:** TODO
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-dfcd-cut-gzip`, cut from the run-branch tip.
**Run:** review/2026-12-31-solution-review-fixes

## Objective

A `.tar.gz` cut short is reported as damaged, and never leaves a short file under a real name.

## Finding

`EXC-03`, severity **High**, in [the review of 2026-12-31](../review/2026-12-31-solution.md), which gives the
full reasoning and the recommended fix. Locations at `64a19f5`:

- `src/Enigma.Backup.Core/Restoring/EntryRestorer.cs:100-109, 202-226`
- `src/Enigma.Backup.Core/Archiving/CompressionStreams.cs:69`
- `src/Enigma.Backup.Core/Restoring/RestoreService.cs:210-215`

## Context & constraints

- **Reproduced:** `GZipStream` returns 500,163 of 1,000,000 bytes from a stream cut in half, without an exception. With `System.IO.Compression.UseStrictValidation` it throws `InvalidDataException`, even when only the trailer is missing.
- The tar reader stops at its end marker, so whatever checks sit behind it (gzip's CRC, Zstandard's epilogue, the container's end marker) only run if the stream is then read to its end.

## Steps

1. `EntryRestorer`: compare the bytes copied with the entry's length before the move; a difference is the "damaged or incomplete" `ArchiveFormatException`.
2. `Directory.Build.props`: set the strict-validation switch once, as a `RuntimeHostConfigurationOption`, for the app and both test projects.
3. `RestoreService`: after the last tar entry, read the decompressed stream to its end.
4. Tests: gzip cut inside a file over an existing one, cut on an entry boundary, trailer missing; the switch is on in the app's runtime configuration.

## Acceptance criteria

- Each cut above ends as "damaged or incomplete" and leaves the existing file as it was.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- Checking contents without restoring (SEC-01).

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Where the switch is set | `Directory.Build.props` | One place covers every executable of the solution | Each csproj; `AppContext.SetSwitch` in Core, a side effect a library should not have |
| Keep the length check when the switch is set | Yes | It guards the invariant itself, whatever the stream below does | Rely on the switch alone |
