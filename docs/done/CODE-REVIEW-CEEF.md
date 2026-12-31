# CODE-REVIEW-CEEF — [Low] Injected restore file system

**Branch:** `review/code-review-ceef-restore-file-system`
**Run:** review/2026-12-31-solution-review-fixes

## Summary

Every change a restore makes to the disk now goes through `IRestoreFileSystem`, whose one implementation is the disk.
A test can put another in its place and make any single step fail, on every platform and without breaking a real file
system. The restorer itself, which decides what a failure means, is what the tests then run.

## Files/modules touched

- Created:
  - `docs/done/CODE-REVIEW-CEEF.md`
  - `src/Enigma.Backup.Core/Restoring/IRestoreFileSystem.cs`
  - `src/Enigma.Backup.Core/Restoring/RestoreFileSystem.cs`
  - `tests/Enigma.Backup.Core.Tests/Restoring/RestoreStepFailureTests.cs`
  - `tests/Enigma.Backup.Core.Tests/TestSupport/FailingRestoreFileSystem.cs`
  - `tests/Enigma.Backup.Core.Tests/TestSupport/RestoreStep.cs`
- Modified:
  - `docs/plan/CODE-REVIEW-CEEF.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Core/Hosting/ServiceCollectionExtensions.cs`
  - `src/Enigma.Backup.Core/Restoring/EntryRestorer.cs`
  - `src/Enigma.Backup.Core/Restoring/RestoreService.cs`
  - `tests/Enigma.Backup.Core.Tests/TestSupport/Archives.cs`
  - `tests/Enigma.Backup.Core.Tests/TestSupport/Pipeline.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Do reads go through it too, as whether a file is there? | No | Nothing in the restore depends on a read that fails, and the seam stays six methods long |
| How does a block that is retried keep its place, now that the file is a stream? | The position is set before each attempt | The same guarantee as before, and a test proves it with a write that fails half-way |

## Deviations & follow-ups

- `RestoreService`'s constructor takes a third argument. The container supplies it.

## Build/test evidence

- Baseline of the run: see [CODE-REVIEW-795F](CODE-REVIEW-795F.md).
- Debug and Release: 0 warnings, 0 errors. Tests: 911 in all, 906 passed, 0 failed, 5 skipped. Baseline: `docs/done/CODE-REVIEW-795F.md`.
- No fix cycle. The new tests fail the creation, a write and the move, each skipped and retried; the deletion of a leftover after a skip and after an abort; the date and the mode. The tests against a real full disk and a real locked folder stay and pass.

## Documentation sweep

- Nothing in `README.md`, `SECURITY.md`, `CLAUDE.md` or `docs/` described the old behaviour.
