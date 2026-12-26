# CODE-REVIEW-3AFA — [Low] Size limit on small files

**Branch:** `review/code-review-3afa-small-file-limit`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

A profile, a checksum file and the settings were read whole, whatever their size, so picking a disk image
in the import dialog loaded all of it before refusing it. A file over 1 MiB is now refused by its length,
with the answers there already were: not a valid profile, an unreadable checksum file, and the default
settings with a line in the log.

## Files/modules touched

- Created:
  - `src/Enigma.Backup.Core/FileInfoExtensions.cs`
  - `docs/done/CODE-REVIEW-3AFA.md`
- Modified:
  - `docs/plan/CODE-REVIEW-3AFA.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Core/Profiles/ProfileStore.cs`
  - `src/Enigma.Backup.Core/Verification/VerificationService.cs`
  - `src/Enigma.Backup.Desktop/Settings/AppSettingsStore.cs`
  - `tests/Enigma.Backup.Core.Tests/Profiles/ProfileStoreTests.cs`
  - `tests/Enigma.Backup.Core.Tests/Verification/VerificationServiceTests.cs`
  - `tests/Enigma.Backup.Desktop.Tests/Settings/AppSettingsStoreTests.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Where the limit lives | A public `FileInfo` extension in Core | Three classes in two projects need the same rule |
| A symbolic link | The length of what it leads to | A link reports the length of its own path, so the plain length the review suggests would let any linked file through |

## Deviations & follow-ups

- None.

## Build/test evidence

- Baseline: the run's, in [CODE-REVIEW-B8A6](CODE-REVIEW-B8A6.md): 591 passed, 0 failed, 0 skipped; 0 warnings.
- After the change: Debug and Release builds with **0 warnings, 0 errors**; the whole suite **676 total, 676 passed, 0 failed, 0 skipped** (Core 305, Desktop 371; both test projects, run side by side).
- 5 test cases added, one of them through a link. Each oversized file is a good one with padding, so that
  only its length can refuse it: with the code before the change, all 5 fail.
- Fix budget: 0 cycles used.

## Documentation sweep

- Nothing to change.
