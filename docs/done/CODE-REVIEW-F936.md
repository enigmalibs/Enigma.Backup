# CODE-REVIEW-F936 — [Low] Remove unexplained ! operators

**Branch:** `review/code-review-f936-null-forgiving`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

Four `!` told the compiler that a value was not null, without saying why. Each is gone: a name that passes
`ProfileName.IsValid` is known not to be null, two patterns take the value they test, and the password is
checked where it is used.

## Files/modules touched

- Created:
  - `docs/done/CODE-REVIEW-F936.md`
- Modified:
  - `docs/plan/CODE-REVIEW-F936.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Core/Backups/BackupService.cs`
  - `src/Enigma.Backup.Core/PortableFileName.cs`
  - `src/Enigma.Backup.Core/Profiles/ProfileName.cs`
  - `src/Enigma.Backup.Desktop/Services/UnhandledErrorBatch.cs`
  - `src/Enigma.Backup.Desktop/ViewModels/ProfileEditorViewModel.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The password in `BackupService` | Checked again right before the container is opened | The compiler sees it there, and a run without a password stops instead of writing an unencrypted archive |

## Deviations & follow-ups

- The plan and the review suggest a second, non-null variable for the password. Whether to encrypt would
  then follow from that variable, and a later mistake with it would write the archive in clear. The check
  keeps the profile as the one thing that decides.

## Build/test evidence

- Baseline: the run's, in [CODE-REVIEW-B8A6](CODE-REVIEW-B8A6.md): 591 passed, 0 failed, 0 skipped; 0 warnings.
- After the change: Debug and Release builds with **0 warnings, 0 errors**; the whole suite **676 total, 676 passed, 0 failed, 0 skipped** (Core 305, Desktop 371; both test projects, run side by side).
- No `!` is left in either project under `src`, and no warning is suppressed there.
- The existing tests cover the four places, and pass unchanged.
- Fix budget: 0 cycles used.

## Documentation sweep

- Nothing to change.
