# FEATURE-C3D8-PHASE01 — Enigma.Avalonia.Desktop 1.6.0

**Run:** feature/2027-01-02-enigma-shell-window

## Summary

Enigma.Avalonia.Desktop moves from 1.4.0 to 1.6.0. The rail is now drawn by the library, as `SmallIconWithTooltip`: the
window's own look for it, an icon with no label, would have hidden how 1.6.0 marks the selected page.

## Files/modules touched

- Modified: `Directory.Packages.props`, `src/Enigma.Backup.Desktop/Views/MainWindow.axaml` + `.cs`, `docs/roadmap.md`,
  `docs/plan/FEATURE-C3D8.md`
- Created: this file

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The entries' accessible names | Set where the entries are made | The library gives the tooltip by itself, and no accessible name |

## Deviations & follow-ups

- The rail's icons are 18 wide instead of 20, the library's size.
- Fix cycles used: 0 of 3.

## Documentation sweep

- Nothing became wrong.

## Build/test evidence

- **Baseline of this run**, on `97a645c`: Debug and Release, 0 warnings, 0 errors; 915 tests, 910 passed, 0 failed,
  5 skipped (explicit).
- After the change: the same figures.
- The real `App` on Avalonia's headless platform, both themes: the rail is 44 wide, marks the page shown, and each of
  its four entries has its tooltip and its accessible name.
