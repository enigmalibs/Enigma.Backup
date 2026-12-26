# CODE-REVIEW-CB8C — [Low] Restored files start private

**Branch:** `review/code-review-cb8c-private-restore`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

A file archived as private was readable by others while its contents were being written, because its own
mode goes on last. On Linux it is now created for its owner alone, and gets its archived mode once it is
complete. If the mode cannot be applied, the file stays private instead of staying open.

## Files/modules touched

- Created:
  - `docs/done/CODE-REVIEW-CB8C.md`
- Modified:
  - `docs/plan/CODE-REVIEW-CB8C.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Core/Restoring/RestoreService.cs`
  - `tests/Enigma.Backup.Core.Tests/Restoring/RestoreServiceTests.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| An entry without a mode, as in a zip | Gets the default mode from the start | The default is also its final mode, so making it private first would protect nothing, and .NET has no way to ask what the default is |

## Deviations & follow-ups

- The plan says that only the owner can read any file during the write. That holds for every entry that
  carries a mode, so not for a zip, for the reason above.
- Folders have the same gap, and are not in the finding: a private folder is created with the default mode
  and gets its own at the very end, so what is in it can be listed by others during the restore.

## Build/test evidence

- Baseline: the run's, in [CODE-REVIEW-B8A6](CODE-REVIEW-B8A6.md): 591 passed, 0 failed, 0 skipped; 0 warnings.
- After the change: Debug and Release builds with **0 warnings, 0 errors**; the whole suite **671 total, 671 passed, 0 failed, 0 skipped** (Core 301, Desktop 370; both test projects, run side by side).
- 2 tests added: the mode during the write and after it, and the final mode of a file from a zip. With the
  code before the change, the first one fails.
- Fix budget: 2 cycles used. Both were the platform analyzer refusing Unix-only calls in the new tests.

## Documentation sweep

- Nothing to change.
