# CODE-REVIEW-F89F — [Low] Log levels of profile failures

**Branch:** `review/code-review-f89f-profile-log-levels`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

Every refused change to a profile was logged as an error saying "A profile operation failed.", and a
profile that could not be read at a reload was not logged at all. The log now names the profile and what
was being done to it, as an error for a disk that fails and as a warning for an ordinary answer such as a
name already taken.

## Files/modules touched

- Created:
  - `docs/done/CODE-REVIEW-F89F.md`
- Modified:
  - `docs/plan/CODE-REVIEW-F89F.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Desktop/ViewModels/ProfileCatalog.cs`
  - `tests/Enigma.Backup.Desktop.Tests/ViewModels/ProfileCatalogTests.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| What names an import | The file it reads | It has no profile name before it succeeds |

## Deviations & follow-ups

- `TryStoreAsync` lives in `ProfileCatalog` since SOLID-02, not in `ProfilesPageViewModel`.

## Build/test evidence

- Baseline: the run's, in [CODE-REVIEW-B8A6](CODE-REVIEW-B8A6.md): 591 passed, 0 failed, 0 skipped; 0 warnings.
- After the change: Debug and Release builds with **0 warnings, 0 errors**; the whole suite **655 total, 655 passed, 0 failed, 0 skipped** (Core 299, Desktop 356; both test projects, run side by side).
- 1 test added: an unreadable profile, a taken name and a full disk each give one entry, with the level,
  the exception and the profile.
- Fix budget: 0 cycles used.

## Documentation sweep

- Nothing to change.
