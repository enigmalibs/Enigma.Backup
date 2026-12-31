# FEATURE-D02A-PHASE01 — Avalonia 12.2.2 & Enigma libraries

**Branch:** `feature/feature-d02a-phase01-avalonia-libraries`
**Run:** feature/2026-12-31-packages-profile-list

## Summary

Avalonia moves from 12.1.4 to 12.2.2, Enigma.Avalonia.Desktop from 1.3.0 to 1.4.0 and the three Enigma.Icons
packages from 1.0.0 to 1.1.1. Two things in the app followed from the library's changes:

- **The run dialog never focuses its button.** 1.4.0 focuses a dialog's main button when it opens, and the
  run dialog's is Cancel. Its host turns that off, and `RunDialog` gives the focus back to the content each
  time it reopens the dialog.
- **The dialogs' buttons follow their commands.** `DialogService` no longer wraps every command and no longer
  sets `IsPrimaryButtonEnabled`: a question's accept command says whether it can be accepted.

## Files/modules touched

- Modified:
  - `Directory.Packages.props`
  - `src/Enigma.Backup.Desktop/Services/DialogService.cs`, `RunDialog.cs`, `ShownRun.cs`
  - `src/Enigma.Backup.Desktop/ViewModels/RunViewModel.cs` (a comment)
  - `src/Enigma.Backup.Desktop/Views/MainWindow.axaml`, `RunView.axaml.cs`, `PatternInputDialog.axaml` (a comment)
  - `CLAUDE.md`, `docs/roadmap.md`, `docs/plan/FEATURE-D02A.md`
- Created: `docs/done/FEATURE-D02A-PHASE01.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| How Enter closes a question without the wrapper | The close is posted | A button runs its command, then closes the dialog. A close from inside the command could let the next dialog open first, and the button would then close that one |
| `FocusMainButton` on the question host | Left on | Every content takes the focus itself and keeps it; the library's focus is a fallback |

## Deviations & follow-ups

- None.

## Documentation sweep

- `CLAUDE.md`: the focus and `CanExecute` paragraph, and where Enigma.Core comes from (1.4.0 no longer
  brings it).

## Build/test evidence

- **Baseline of the run**, on the run branch before its first dev: Debug and Release with 0 warnings, 0
  errors; **725 tests, 725 passed, 0 failed, 0 skipped**.
- After the change: the same figures in both configurations.
- The dialog services have no headless tests, so they were driven in the real `App` on Avalonia's headless
  platform, with real keys and clicks, from a throwaway project outside the repository. All passed:
  - during a run: focus on the content, Enter and Space do not cancel, Escape and a click outside change
    nothing and leave the focus on the content; once over, Enter and Escape close the outcome;
  - an unreadable file asks above the run; after the answer the focus is back on the run;
  - an invalid profile name greys OK out and Enter does nothing; a valid one is accepted by Enter; Cancel
    closes a confirmation; Enter closes About.
- Release build in a real window (X11): the page and its texts are there, and `SIGTERM` ends it in 11 ms.
- Fix budget: 0 cycles used.
