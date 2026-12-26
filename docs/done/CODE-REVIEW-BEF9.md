# CODE-REVIEW-BEF9 — [Low] Buttons grow with their text

**Branch:** `review/code-review-bef9-button-min-height`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

Five buttons had a fixed height of 32 or 34 pixels, which cuts a label larger than the designer's. The
height is now a minimum.

## Files/modules touched

- Created:
  - `docs/done/CODE-REVIEW-BEF9.md`
- Modified:
  - `docs/plan/CODE-REVIEW-BEF9.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Desktop/Views/Pages/BackupPage.axaml`
  - `src/Enigma.Backup.Desktop/Views/Pages/SettingsPage.axaml`
  - `src/Enigma.Backup.Desktop/Views/Pages/VerifyRestorePage.axaml`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| One button class for all five | No | They have two heights between them, and a class for one property would say less than the property does |

## Deviations & follow-ups

- None.

## Build/test evidence

- Baseline: the run's, in [CODE-REVIEW-B8A6](CODE-REVIEW-B8A6.md): 591 passed, 0 failed, 0 skipped; 0 warnings.
- After the change: Debug and Release builds with **0 warnings, 0 errors**; the whole suite **654 total, 654 passed, 0 failed, 0 skipped** (Core 299, Desktop 355; both test projects, run side by side).
- The four pages in both themes are pixel for pixel what they were.
- No button in `Views/` has a fixed height left.
- Fix budget: 0 cycles used.

## Documentation sweep

- Nothing to change.
