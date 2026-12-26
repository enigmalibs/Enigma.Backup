# CODE-REVIEW-C042 — [Medium] Test the dialog plumbing

**Branch:** `review/code-review-c042-dialog-plumbing-tests`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

"The dialogs take turns" and "a run's dialog reopens while the run is going" were only in classes that
hold Avalonia controls, so nothing automated watched them. They are now two plain classes:
`DialogTurns`, the one-slot gate, and `ShownRun`, which follows the run on screen and decides what a close
means. `DialogService` and `RunDialog` keep only the calls on the control.

## Files/modules touched

- Created:
  - `src/Enigma.Backup.Desktop/Services/DialogTurns.cs`
  - `src/Enigma.Backup.Desktop/Services/ShownRun.cs`
  - `tests/Enigma.Backup.Desktop.Tests/Services/DialogTurnsTests.cs`
  - `tests/Enigma.Backup.Desktop.Tests/Services/ShownRunTests.cs`
  - `docs/done/CODE-REVIEW-C042.md`
- Modified:
  - `CLAUDE.md`
  - `docs/plan/CODE-REVIEW-C042.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Desktop/Services/DialogService.cs`
  - `src/Enigma.Backup.Desktop/Services/RunDialog.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Where the outcome's Enter goes | Into `ShownRun` with the rest | "Close only a run that is over" is the same rule seen from the other side |
| A question whose run was stopped before asking | Decided by the gate, not by a check in front of it | Waiting with a cancelled token already gives that answer, so there is one path instead of two |

## Deviations & follow-ups

- None.

## Build/test evidence

- Baseline: the run's, in [CODE-REVIEW-B8A6](CODE-REVIEW-B8A6.md): 591 passed, 0 failed, 0 skipped; 0 warnings.
- After the change: Debug and Release builds with **0 warnings, 0 errors**; the whole suite **645 total, 645 passed, 0 failed, 0 skipped** (Core 291, Desktop 354; both test projects, run side by side).
- 9 tests added: `DialogTurnsTests` (waiting, a dialog that fails, stopped before asking, stopped while
  waiting) and `ShownRunTests` (every close undone while running, Cancel included, closed for good once
  over, Enter, a run no longer shown).
- Real app, run headless: the seven dialogs look as before, and a backup's dialog goes from running to its
  outcome.
- Fix budget: 0 cycles used.

## Documentation sweep

- `CLAUDE.md`: the two invariants name the classes that hold them.
