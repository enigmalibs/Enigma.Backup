# CODE-REVIEW-B8A6 — [High] Restore writes whole files only

**Branch:** `review/code-review-b8a6-whole-file-restore`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

A restore wrote straight over the destination file, so a cancel, a full disk or a damaged archive in the
middle of a file left a truncated file under the real name, and an overwrite had already destroyed the
old one. Each file is now written under a temporary name in its own destination folder, given its
timestamp and mode there, and moved over the real name once it is complete. Whatever stops it before the
move deletes the temporary file and leaves the destination as it was.

## Files/modules touched

- Created:
  - `docs/done/CODE-REVIEW-B8A6.md`
- Modified:
  - `CLAUDE.md`
  - `docs/plan/CODE-REVIEW-B8A6.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Core/Restoring/RestoreService.cs`
  - `tests/Enigma.Backup.Core.Tests/Restoring/RestoreServiceTests.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Temporary name | `.<random>.restoring`, without the entry's name in it | An entry's name can already be 255 bytes long, and a longer one could not be created. A test pins it |
| Wording of the cancelled outcome | Unchanged | "The restore was cancelled." is true now that no half-written file can exist |

## Deviations & follow-ups

- The plan counted a file's bytes only once it is in place. They are still counted as they are written,
  because the progress bar needs them; the final figure is only returned by a restore that did not fail.
- Overwriting now replaces the directory entry. A destination that is a symbolic link is replaced by the
  file instead of being written through, and a file in a folder the user cannot write to can no longer be
  overwritten in place. Both are the usual price of replacing a file atomically.

## Build/test evidence

- **Run baseline** (run branch `review/2026-12-26-solution-review-fixes` @ `e875afa`, before this dev):
  - `dotnet build Enigma.Backup.slnx` and `-c Release`: 0 warnings, 0 errors;
  - `dotnet test --solution Enigma.Backup.slnx`: 591 total, 591 passed, 0 failed, 0 skipped;
  - no pre-existing warnings or failures.
- After the change: Debug and Release builds with **0 warnings, 0 errors**; the whole suite **597 total, 597 passed, 0 failed, 0 skipped** (Core 268, Desktop 329; both test projects, run side by side).
- 6 tests added in `RestoreServiceTests`: cancelled mid-file over an existing file (tar and zip), cancelled
  mid-file on a new one, an archive cut short inside a file, the stamp of an overwritten file, a name of
  the maximum length.
- Fix budget: 0 cycles used.

## Documentation sweep

- `CLAUDE.md`, *The pipeline is single-pass and streaming*: says how a restore writes a file.
