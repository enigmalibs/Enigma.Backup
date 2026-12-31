# CODE-REVIEW-AACF — [Low] Archives start private

**Branch:** `review/code-review-aacf-private-archives`
**Run:** review/2026-12-31-solution-review-fixes

## Summary

On Linux and macOS a new archive was created with the default mode, which with the usual umask lets every user of
the machine read it, even when the files in it were private. It is now created with mode 600, from its first byte.
On Windows it still takes the access rules of its folder.

## Files/modules touched

- Created:
  - `docs/done/CODE-REVIEW-AACF.md`
- Modified:
  - `README.md`
  - `docs/plan/CODE-REVIEW-AACF.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Core/Backups/BackupService.cs`
  - `tests/Enigma.Backup.Core.Tests/Backups/BackupServiceTests.cs`

## Decisions taken at build time

None beyond the plan.

## Deviations & follow-ups

- A drive that keeps no modes, as an exFAT stick, was not tried here: mounting one needs root. The mode is an argument of the call that creates the file, which such a drive ignores.
- Archives written by earlier versions keep the mode they have.

## Build/test evidence

- Baseline of the run: see [CODE-REVIEW-795F](CODE-REVIEW-795F.md).
- Debug and Release: 0 warnings, 0 errors. Tests: 891 in all, 886 passed, 0 failed, 5 skipped. Baseline: `docs/done/CODE-REVIEW-795F.md`.
- No fix cycle. The new test reads the mode at every progress report of a run and at its end, under umask 022.

## Documentation sweep

- `README.md`: *What a backup run writes* names the mode and how to share an archive.
