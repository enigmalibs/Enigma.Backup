# CODE-REVIEW-2AC8 — [Low] One path-comparison rule

**Branch:** `review/code-review-2ac8-path-comparison`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

Whether two paths are the same one was written out three times: for the scan, for the profile store and for
the profile editor. `PathUtilities.Comparison` is now the only definition, and the other two use it.

## Files/modules touched

- Created:
  - `docs/done/CODE-REVIEW-2AC8.md`
- Modified:
  - `docs/plan/CODE-REVIEW-2AC8.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Core/Profiles/ProfileStore.cs`
  - `src/Enigma.Backup.Core/Scanning/PathUtilities.cs`
  - `src/Enigma.Backup.Desktop/ViewModels/ProfileEditorViewModel.cs`
  - `tests/Enigma.Backup.Desktop.Tests/ViewModels/ProfileEditorViewModelTests.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| How the Desktop reaches it | `PathUtilities` is public, with every member but `Comparison` internal | The Desktop needs the rule, not the scan's path arithmetic |

## Deviations & follow-ups

- None.

## Build/test evidence

- Baseline: the run's, in [CODE-REVIEW-B8A6](CODE-REVIEW-B8A6.md): 591 passed, 0 failed, 0 skipped; 0 warnings.
- After the change: Debug and Release builds with **0 warnings, 0 errors**; the whole suite **654 total, 654 passed, 0 failed, 0 skipped** (Core 299, Desktop 355; both test projects, run side by side).
- 1 test added: the editor lists two inputs that differ only in case once or twice, as the scan's rule
  says for the platform. One `IsMacOS()` is left in `src/`.
- Fix budget: 0 cycles used.

## Documentation sweep

- Nothing to change.
