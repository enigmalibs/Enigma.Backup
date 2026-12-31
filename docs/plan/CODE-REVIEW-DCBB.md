# CODE-REVIEW-DCBB — [High] Round trips of untidy trees

**Status:** DONE
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-dcbb-untidy-trees`, cut from the run-branch tip.
**Run:** review/2026-12-31-solution-review-fixes

## Objective

The round trips cover what real file systems hold, for every format, and other programs' reading of our archives.

## Finding

`TEST-01`, severity **High**, in [the review of 2026-12-31](../review/2026-12-31-solution.md), which gives the
full reasoning and the recommended fix. Locations at `64a19f5`:

- `tests/Enigma.Backup.Core.Tests/Archiving/RoundTripTests.cs:29, 120`
- `tests/Enigma.Backup.Core.Tests/Encryption/EncryptedRoundTripTests.cs:33`
- `tests/Enigma.Backup.Core.Tests/Restoring/RestoreServiceTests.cs:157-173, 376-394`
- `tests/Enigma.Backup.Core.Tests/Scanning/InputScannerTests.cs:182-193`

## Context & constraints

- Builds on EXC-01 to EXC-06, whose own tests stay where they are.
- The formats change shape at 4 GiB (zip64) and 8 GiB (tar's octal size field). Such a test writes gigabytes, so it cannot run every time.

## Steps

1. `TestSupport/UntidyTree`: names with backslash, colon, quotes, newline, leading and trailing spaces and dots, 255 bytes, decomposed Unicode; an empty file; dates before 1970 and far ahead; a read-only file; on Linux a pipe and a file link. Only what the platform allows.
2. One theory over `.tar.zst`, `.tar.gz`, `.zip`, `.tar.zst.enc`, `.tar.gz.enc`: back up, verify, restore, compare the trees; the pipe is exactly what is left out.
3. The same tree read by the system's `tar` and `unzip`, skipped where they are missing.
4. Large files (4.5 GiB and 9 GiB, sparse) as `Explicit` tests, run once for this item.

## Acceptance criteria

- The theory passes for every format.
- The large-file tests have been run here, and the completion record says with what result.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- Running the large-file tests by default.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| How the large tests are opted into | xUnit v3's `Explicit = true` | It is the framework's own switch, and a normal run does not count them as skipped | An environment variable |
