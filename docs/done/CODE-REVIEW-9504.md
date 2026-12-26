# CODE-REVIEW-9504 — [Low] No raw exception messages shown

**Branch:** `review/code-review-9504-app-worded-errors`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

Four places passed on whatever an exception said, which for a disk or permission failure is the runtime's
wording, written for developers and in the system's language. `Exception.UserMessage` now gives Core's own
exceptions as they are worded, and a sentence of the app's for everything else. The original goes to the log.

## Files/modules touched

- Created:
  - `src/Enigma.Backup.Desktop/Services/ExceptionExtensions.cs`
  - `tests/Enigma.Backup.Desktop.Tests/Services/ExceptionExtensionsTests.cs`
  - `docs/done/CODE-REVIEW-9504.md`
- Modified:
  - `docs/plan/CODE-REVIEW-9504.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Desktop/ViewModels/ProfileCatalog.cs`
  - `src/Enigma.Backup.Desktop/ViewModels/RunCoordinator.cs`
  - `tests/Enigma.Backup.Desktop.Tests/ViewModels/BackupPageViewModelRunTests.cs`
  - `tests/Enigma.Backup.Desktop.Tests/ViewModels/ProfileCatalogTests.cs`
  - `tests/Enigma.Backup.Desktop.Tests/ViewModels/ProfilesPageViewModelTests.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| How finely to tell runtime failures apart | A missing file, by name, a refused access, a full disk, and one sentence for the rest | They are the ones a user can act on. A restore onto a full disk would otherwise have lost the one fact that matters |
| How a full disk is recognised | By its error code, on Linux, macOS and Windows | .NET has no exception of its own for it |

## Deviations & follow-ups

- The `ArgumentException`s in `BackupService` are worded to be read, and now give the general sentence. The
  window asks for the output folder and the password before a run, so neither is reached from it.
- Messages of Core that quote the runtime ("could not be read: ...") are shown as they are, as planned.

## Build/test evidence

- Baseline: the run's, in [CODE-REVIEW-B8A6](CODE-REVIEW-B8A6.md): 591 passed, 0 failed, 0 skipped; 0 warnings.
- After the change: Debug and Release builds with **0 warnings, 0 errors**; the whole suite **666 total, 666 passed, 0 failed, 0 skipped** (Core 299, Desktop 367; both test projects, run side by side).
- 11 test cases added: each of Core's exceptions, each kind of runtime failure, and a full disk by its
  documented codes and as this system really reports it.
- 3 tests that pinned a runtime message now pin the app's sentence.
- Fix budget: 0 cycles used.

## Documentation sweep

- Nothing to change.
