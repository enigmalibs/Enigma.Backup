# CODE-REVIEW-4E59 — [Low] Cancellation tokens in the Desktop

**Branch:** `review/code-review-4e59-desktop-tokens`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

The Desktop never passed a token to the profile store, and three of its async members took none. Each takes
one now, and every call the Profiles page makes to the store carries one that is cancelled as the app
closes. A call stopped that way is not made, and nothing is said about it.

## Files/modules touched

- Created:
  - `tests/Enigma.Backup.Desktop.Tests/TestSupport/FakeAppLifetime.cs`
  - `docs/done/CODE-REVIEW-4E59.md`
- Modified:
  - `docs/plan/CODE-REVIEW-4E59.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Desktop/Services/IRunDialog.cs`
  - `src/Enigma.Backup.Desktop/Services/IShellLauncher.cs`
  - `src/Enigma.Backup.Desktop/Services/RunDialog.cs`
  - `src/Enigma.Backup.Desktop/Services/ShellLauncher.cs`
  - `src/Enigma.Backup.Desktop/ViewModels/ProfileCatalog.cs`
  - `src/Enigma.Backup.Desktop/ViewModels/ProfilesPageViewModel.cs`
  - `src/Enigma.Backup.Desktop/ViewModels/RunCoordinator.cs`
  - `src/Enigma.Backup.Desktop/ViewModels/SettingsPageViewModel.cs`
  - `tests/Enigma.Backup.Desktop.Tests/Hosting/ServiceCollectionExtensionsTests.cs`
  - `tests/Enigma.Backup.Desktop.Tests/Integration/WindowEndToEndTests.cs`
  - `tests/Enigma.Backup.Desktop.Tests/TestSupport/FakeProfileStore.cs`
  - `tests/Enigma.Backup.Desktop.Tests/TestSupport/FakeRunDialog.cs`
  - `tests/Enigma.Backup.Desktop.Tests/TestSupport/FakeShellLauncher.cs`
  - `tests/Enigma.Backup.Desktop.Tests/TestSupport/Harness.cs`
  - `tests/Enigma.Backup.Desktop.Tests/ViewModels/ProfileCatalogTests.cs`
  - `tests/Enigma.Backup.Desktop.Tests/ViewModels/ProfilesPageViewModelTests.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The source | The host's own `ApplicationStopping` | It is already the one thing cancelled when the app closes, and a test can replace it |
| Where a cancellation ends | In `ProfileCatalog`, as "not made" | Every caller already handles that answer |

## Deviations & follow-ups

- Found on the way, and not part of the review: closing the window while a backup is running leaves the
  unfinished archive in the output folder under its final name, without a checksum file and without a
  question. Seen in the real app. It was so before this run, and deserves an item of its own.

## Build/test evidence

- Baseline: the run's, in [CODE-REVIEW-B8A6](CODE-REVIEW-B8A6.md): 591 passed, 0 failed, 0 skipped; 0 warnings.
- After the change: Debug and Release builds with **0 warnings, 0 errors**; the whole suite **669 total, 669 passed, 0 failed, 0 skipped** (Core 299, Desktop 370; both test projects, run side by side).
- 1 test added: with the app closing, each of the six commands reaches the store with the token, changes
  nothing and says nothing. The fake store now honours the token it is given.
- The real app starts and shows its pages pixel for pixel as before.
- Fix budget: 1 cycle used. The first build failed because existing tests called the catalog without the
  token it now takes, which the xUnit analyzer refuses.

## Documentation sweep

- Nothing to change.
