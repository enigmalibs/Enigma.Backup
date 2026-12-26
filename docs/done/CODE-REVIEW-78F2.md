# CODE-REVIEW-78F2 — [Low] Async zip calls

**Branch:** `review/code-review-78f2-async-zip`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

The zip was opened, written and closed through blocking calls, under a comment saying that `ZipArchive` had
no others. .NET 10 has them, and both directions use them now.

## Files/modules touched

- Created:
  - `docs/done/CODE-REVIEW-78F2.md`
- Modified:
  - `docs/plan/CODE-REVIEW-78F2.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Core/Archiving/ZipEntryWriter.cs`
  - `src/Enigma.Backup.Core/Restoring/RestoreService.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The archive being written is still made by the constructor | Kept | In that mode it neither reads nor writes, and `CreateAsync` would need an async factory for nothing |

## Deviations & follow-ups

- The runtime still blocks in two places of its own: it reads the central directory when the entries are
  listed, and writes a few bytes when an entry is closed. Seen by watching the calls it makes on a stream.
  The Desktop runs all of it off the UI thread.

## Build/test evidence

- Baseline: the run's, in [CODE-REVIEW-B8A6](CODE-REVIEW-B8A6.md): 591 passed, 0 failed, 0 skipped; 0 warnings.
- After the change: Debug and Release builds with **0 warnings, 0 errors**; the whole suite **668 total, 668 passed, 0 failed, 0 skipped** (Core 299, Desktop 369; both test projects, run side by side).
- A tree of 137 files backed up with the code before and after: the two archives are byte for byte the
  same, and both restore to the tree they came from. `unzip` and Python read the new one without an error.
- The zip tests pass unchanged. `HashingWriteStream.CanSeek` was not touched.
- Fix budget: 0 cycles used.

## Documentation sweep

- Nothing to change.
