# FEATURE-C3D8-PHASE02 — The window on the shell

**Run:** feature/2027-01-02-enigma-shell-window

## Summary

`MainWindow` is the library's `ShellWindow`. The library draws the title bar, with the app's icon and the title on the
left, paints the background, places the rail and owns the host the questions are asked on. The dialogs for a profile and
for a run are a control of their own, `WindowDialogs`, put in the shell's layer just under that host: they cover the rail
and stay under the questions.

## Files/modules touched

- Created: `src/Enigma.Backup.Desktop/Views/WindowDialogs.axaml` + `.cs`, this file
- Modified: `src/Enigma.Backup.Desktop/Views/MainWindow.axaml` + `.cs`, `src/Enigma.Backup.Desktop/App.axaml.cs`,
  `CLAUDE.md`, `docs/roadmap.md`, `docs/plan/FEATURE-C3D8.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The room a large dialog is sized for | The size of `WindowDialogs` itself | The shell already takes the title bar off it |
| The smallest height of the window | 644 instead of 600 | The title bar is 44 high and was the system's before: the pages keep their room |
| A shell without the part the dialogs go under | The start fails, with the part's name | A question hidden behind a run would look like a hang |

## Deviations & follow-ups

- Step 5, the title bar's items disabled under an open dialog, moves to PHASE03: there are no buttons yet.
- Fix cycles used: 0 of 3.

## Documentation sweep

- `CLAUDE.md`: the window's background, the order of the dialog hosts, why the rail has no service.

## Build/test evidence

- Baseline: `FEATURE-C3D8-PHASE01.md`. Debug and Release, 0 warnings, 0 errors; 915 tests, 910 passed, 0 failed,
  5 skipped (explicit).
- The real `App` on Avalonia's headless platform, both themes: the icon and the title are in the bar; no menu bar, status
  bar, right panel or panel button; an encrypted backup with an unreadable file asks for its password and then *Skip*
  above the run, which covers the rail; the profile form at 1120 × 860 and 820 × 644 has the size and the edge it should,
  with a question above it; a dropped file is added; the order holds after a maximize and a second template; the close
  button closes.
