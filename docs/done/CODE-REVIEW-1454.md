# CODE-REVIEW-1454 — [Medium] Delete only our own archive

**Branch:** `review/code-review-1454-delete-own-archive`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

The output name was found free, then created later, and the cleanup deleted that path whoever had made
it: two backups started in the same second could end with one deleting the other's archive. The file is
now created first, before the cleanup that may delete it. When the name turns out to be taken, the next
free one is tried. The checksum file is deleted only if this run had started writing it.

## Files/modules touched

- Created:
  - `docs/done/CODE-REVIEW-1454.md`
- Modified:
  - `docs/plan/CODE-REVIEW-1454.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Core/Backups/BackupService.cs`
  - `tests/Enigma.Backup.Core.Tests/Backups/BackupServiceTests.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| A checksum file already there under the archive's name | Overwritten by a run that succeeds, left alone by one that fails | It can only belong to an archive that is gone, and the new archive needs that name |
| How to test the gap between finding and creating | Four backups that all wait for each other when they ask for the time | A run asks for it in the step before it looks for a name, so they all look at once |

## Deviations & follow-ups

- None.

## Build/test evidence

- Baseline: the run's, in [CODE-REVIEW-B8A6](CODE-REVIEW-B8A6.md): 591 passed, 0 failed, 0 skipped; 0 warnings.
- After the change: Debug and Release builds with **0 warnings, 0 errors**; the whole suite **623 total, 623 passed, 0 failed, 0 skipped** (Core 281, Desktop 342; both test projects, run side by side).
- 2 tests added: four backups at once under one name each keep a whole archive of their own, and a
  cancelled run leaves a checksum file it did not write.
- Against the old `BackupService` both tests fail, in each of three runs.
- Fix budget: 0 cycles used.

## Documentation sweep

- Nothing to change.
