# CODE-REVIEW-7045 — [Medium] Verify reads the file once

**Branch:** `review/code-review-7045-verify-once`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

Checking an encrypted archive hashed all of it, heard that a password was needed, asked for it, and read
everything again. `IVerificationService.NeedsPasswordAsync` answers that question from the first four
bytes, so the page asks first and verifies once: with the password, or without it for the checksum alone
when the question is dismissed.

## Files/modules touched

- Created:
  - `docs/done/CODE-REVIEW-7045.md`
- Modified:
  - `docs/plan/CODE-REVIEW-7045.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Core/Verification/IVerificationService.cs`
  - `src/Enigma.Backup.Core/Verification/VerificationService.cs`
  - `src/Enigma.Backup.Desktop/ViewModels/VerifyRestorePageViewModel.cs`
  - `tests/Enigma.Backup.Core.Tests/Encryption/Ebk1ContainerTests.cs`
  - `tests/Enigma.Backup.Desktop.Tests/TestSupport/FakeRunServices.cs`
  - `tests/Enigma.Backup.Desktop.Tests/ViewModels/VerifyRestorePageViewModelTests.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| An encrypted archive with no usable checksum file | Needs no password | The check ends there, and asking for a password only to say so would be odd. It was not asked for before either |
| An archive whose checksum does not match | The password is asked for first now | The mismatch is known only once the file has been read, which is what must not happen twice |

## Deviations & follow-ups

- None.

## Build/test evidence

- Baseline: the run's, in [CODE-REVIEW-B8A6](CODE-REVIEW-B8A6.md): 591 passed, 0 failed, 0 skipped; 0 warnings.
- After the change: Debug and Release builds with **0 warnings, 0 errors**; the whole suite **653 total, 653 passed, 0 failed, 0 skipped** (Core 299, Desktop 354; both test projects, run side by side).
- 2 tests added in Core: the answer comes from the marker alone, and is no wherever a password would
  change nothing. 3 page tests changed: an encrypted archive is now read once, not twice.
- Fix budget: 0 cycles used.

## Documentation sweep

- Nothing to change: no document described the order.
