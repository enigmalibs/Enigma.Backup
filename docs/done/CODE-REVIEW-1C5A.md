# CODE-REVIEW-1C5A — [Low] One caption text style

**Branch:** `review/code-review-1c5a-caption-style`
**Run:** review/2026-12-31-solution-review-fixes

## Summary

Seven elements set a font size of 12 by hand. They now carry the class `caption`, in `Styles/Shared.axaml`, so the
size of small print is decided once.

## Files/modules touched

- Created:
  - `docs/done/CODE-REVIEW-1C5A.md`
- Modified:
  - `CLAUDE.md`
  - `docs/plan/CODE-REVIEW-1C5A.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Desktop/Styles/Shared.axaml`
  - `src/Enigma.Backup.Desktop/Views/ErrorDecisionDialog.axaml`
  - `src/Enigma.Backup.Desktop/Views/InputsEditor.axaml`
  - `src/Enigma.Backup.Desktop/Views/PatternInputDialog.axaml`
  - `src/Enigma.Backup.Desktop/Views/ProfileBrowser.axaml`
  - `src/Enigma.Backup.Desktop/Views/RunView.axaml`
  - `src/Enigma.Backup.Desktop/Views/UnhandledErrorDialog.axaml`

## Decisions taken at build time

None beyond the plan.

## Deviations & follow-ups

- The selector is `:is(Control)`, as `mono` has it, because one of the seven is the text box with an error's details.

## Build/test evidence

- Baseline of the run: see [CODE-REVIEW-795F](CODE-REVIEW-795F.md).
- Debug and Release: 0 warnings, 0 errors. Tests: 911 in all, 906 passed, 0 failed, 5 skipped. Baseline: `docs/done/CODE-REVIEW-795F.md`.
- No fix cycle. The real window, run headlessly before and after: six screens in the light and the dark theme, which show all seven places, are the same to the byte.

## Documentation sweep

- `CLAUDE.md`: the list of shared looks names `caption`.
