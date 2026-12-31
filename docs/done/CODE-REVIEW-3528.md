# CODE-REVIEW-3528 — [Medium] Runners for the pages' runs

**Branch:** `review/code-review-3528-page-runners`
**Run:** review/2026-12-31-solution-review-fixes

## Summary

The three pages that do work took five or six services each, and held how a run goes next to what the page shows.
`BackupRunner`, `RestoreRunner` and `VerificationRunner` now own the password prompt, the question handlers, the
progress lines and the call to the coordinator. The Profiles page hands its work to `ProfileOperations` (delete,
import, export) and `ProfileFormFactory` (the forms). Every page takes four things at most, and nothing behaves
differently.

## Files/modules touched

- Created:
  - `docs/done/CODE-REVIEW-3528.md`
  - `src/Enigma.Backup.Desktop/Services/BackupRunner.cs`
  - `src/Enigma.Backup.Desktop/Services/ProfileFormFactory.cs`
  - `src/Enigma.Backup.Desktop/Services/ProfileOperations.cs`
  - `src/Enigma.Backup.Desktop/Services/RestoreRunner.cs`
  - `src/Enigma.Backup.Desktop/Services/VerificationRunner.cs`
- Modified:
  - `docs/plan/CODE-REVIEW-3528.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Desktop/Hosting/ServiceCollectionExtensions.cs`
  - `src/Enigma.Backup.Desktop/ViewModels/BackupPageViewModel.cs`
  - `src/Enigma.Backup.Desktop/ViewModels/ProfilesPageViewModel.cs`
  - `src/Enigma.Backup.Desktop/ViewModels/VerifyRestorePageViewModel.cs`
  - `tests/Enigma.Backup.Desktop.Tests/TestSupport/Harness.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The Profiles page after its import, export and delete had moved | A second class, `ProfileFormFactory`, for the forms | With `ProfileOperations` alone the page still needed five services |
| How the Backup page knows that something is running | From the coordinator its runner exposes | Taking it as well would have been a fifth parameter |

## Deviations & follow-ups

- The plan moved the tests of the runs to the runners. They stay on the pages: every one passes unchanged through the
  new classes, which is the proof that nothing behaves differently.

## Build/test evidence

- Baseline of the run: see [CODE-REVIEW-795F](CODE-REVIEW-795F.md).
- Debug and Release with 0 warnings, 0 errors; **846 total, 841 passed, 0 failed, 5 skipped** (the explicit ones).
- No test was changed; only `TestSupport/Harness.cs` builds the pages differently. The end-to-end tests drive the
  real container.
- Fix budget: 0 cycles used.

## Documentation sweep

- Nothing in `README.md`, `SECURITY.md`, `CLAUDE.md` or `docs/` described the old behaviour.
