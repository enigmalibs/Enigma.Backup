# FEATURE-1AB0 — Exclude patterns behind a toggle

**Branch:** `feature/feature-1ab0-exclude-toggle`
**Run:** feature/2026-12-31-packages-profile-list

## Summary

The exclude patterns are a card with a switch, `Hidden` until it is turned to `Shown`. The switch only shows
and hides: patterns that exist still apply, the card counts them, and a profile that has some opens with them
shown. Switching it is not an edit, and nothing about it is saved.

## Files/modules touched

- Modified:
  - `src/Enigma.Backup.Desktop/ViewModels/ProfileEditorViewModel.cs`, `Views/InputsEditor.axaml`
  - `tests/Enigma.Backup.Desktop.Tests/ViewModels/ProfileEditorViewModelTests.cs`
  - `README.md`, `docs/QA-CHECKLIST.md`, `docs/roadmap.md`, `docs/plan/FEATURE-1AB0.md`
- Created: `docs/done/FEATURE-1AB0.md`

## Decisions taken at build time

- None.

## Deviations & follow-ups

- None.

## Documentation sweep

- README, *Using it*, step 2; QA checklist, 3.4.

## Build/test evidence

- Baseline: `docs/done/FEATURE-D02A-PHASE01.md`.
- Debug and Release: 0 warnings, 0 errors; **730 total, 730 passed, 0 failed, 0 skipped** in each (3 added).
- Driven in the real `App` on Avalonia's headless platform: hidden at first; shown by the switch; a pattern
  added with Enter and counted on the card; hidden again, still counted and still in the profile.
- Fix budget: 0 cycles used.
