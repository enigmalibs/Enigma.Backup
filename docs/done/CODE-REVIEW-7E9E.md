# CODE-REVIEW-7E9E — [Low] One monospace font resource

**Branch:** `review/code-review-7e9e-monospace-font`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

Three dialogs asked for the font `monospace`, which is an alias Linux knows and Windows does not. A `mono`
class in `Styles/Shared.axaml` now says it once: `monospace`, and on Windows Cascadia Mono or Consolas.

## Files/modules touched

- Created:
  - `docs/done/CODE-REVIEW-7E9E.md`
- Modified:
  - `CLAUDE.md`
  - `docs/plan/CODE-REVIEW-7E9E.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Desktop/Styles/Shared.axaml`
  - `src/Enigma.Backup.Desktop/Views/ErrorDecisionDialog.axaml`
  - `src/Enigma.Backup.Desktop/Views/RestoreConflictDialog.axaml`
  - `src/Enigma.Backup.Desktop/Views/UnhandledErrorDialog.axaml`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| One list of fallbacks, or a choice by platform | By platform | The list the finding proposes was tried, and on this machine it gave a proportional font: Avalonia understands the alias only when it stands alone |
| A resource or a class | A class | It is a look more than one view shares, which is what `Shared.axaml` holds |

## Deviations & follow-ups

- Not the finding's list, for the reason above.
- A first version of the class compiled, passed the suite and crashed at start, because the platform value
  reached the setter as text. It was found by running the app, and is typed now.
- Not seen on Windows: that Cascadia Mono or Consolas is picked there is read from how Avalonia resolves a
  list here, where a list naming one installed font finds it.

## Build/test evidence

- Baseline: the run's, in [CODE-REVIEW-B8A6](CODE-REVIEW-B8A6.md): 591 passed, 0 failed, 0 skipped; 0 warnings.
- After the change: Debug and Release builds with **0 warnings, 0 errors**; the whole suite **654 total, 654 passed, 0 failed, 0 skipped** (Core 299, Desktop 355; both test projects, run side by side).
- Real app, headless: the unreadable-file and conflict dialogs look as before, and the error details are
  monospaced. With the finding's list, the first two were not.
- No test added: it is markup, which the headless view-model tests do not load.
- Fix budget: 0 cycles used.

## Documentation sweep

- `CLAUDE.md`: `mono` joins the list of shared classes.
