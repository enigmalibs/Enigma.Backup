# FEATURE-2BE4 — Release 1.10.0

**Run:** feature/2027-01-02-enigma-shell-window

## Summary

The repository is release-ready at **1.10.0**, with the two items of this run: the window on the Enigma shell, and the
password prompt on Enigma editors. None was quarantined.

- `Directory.Build.props`: `<Version>1.10.0</Version>`.
- `RELEASENOTES.md`: a new top section, with what was not tried. README: the callout and the zip names. `SECURITY.md`:
  1.10.x is supported, and 1.9.x is not.
- `docs/QA-CHECKLIST.md`: a "Since 1.10.0" note, 8.13 at the new version, and *What was verified for 1.10.0*.
- One correction to the window, found by testing the zip: see *Deviations*.

## Files/modules touched

- Modified: `Directory.Build.props`, `README.md`, `RELEASENOTES.md`, `SECURITY.md`, `docs/QA-CHECKLIST.md`,
  `docs/roadmap.md`, `docs/plan/FEATURE-2BE4.md`, `src/Enigma.Backup.Desktop/Views/MainWindow.axaml.cs`
- Created: this file

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| What are the zips built from? | Built and driven before this commit, then built again from it | About names the commit it was built from, as for 1.9.0 |
| How is the title bar tried? | A simulated mouse, in a private KDE session | It replaces the system's, and the library had not tried it with a real pointer |
| The border line near the smallest size | Announced, not worked around | Avalonia leaves the shadow out of the minimum when it lays the frame out. Only its internals could be changed from here |

## Deviations & follow-ups

- **The window's smallest size counted its shadow on Linux**: the pages could get 740 × 564 instead of 820 × 644. The
  window now adds the shadow's room to its minimum.
- **For Enigma.Avalonia:** both effects of the shadow on `MinWidth` and `MinHeight` would be better solved in the
  shell. Every app on it has them.
- **For the maintainer:** the merges into `develop` and `main`, the tag, the pushes and the GitHub release; the zips once
  more from the tag; the QA checklist by hand, on Windows above all; the MSI, on Windows.

## Build/test evidence

- Baseline: `FEATURE-C3D8-PHASE01.md`. Debug and Release, 0 warnings, 0 errors; 948 tests, 943 passed, 0 failed,
  5 skipped (explicit, with files of 4.5 and 9 GiB; Core has not changed, so they were not run).
- `dotnet list package`: nothing `--outdated`, nothing `--vulnerable --include-transitive`.
- `./publish.sh`: both zips hold two files. The extracted Linux app backed up, verified and restored for real, plain and
  encrypted: see *What was verified for 1.10.0* in the QA checklist.
- The title bar with a simulated mouse, on the real window: 10 checks, all pass, down to 820 × 644.
- The headless driver: 279 checks, all pass. Its first run after the new minimum failed 17, because that platform draws
  no shadow and its window was 80 too large each way; the driver was corrected, not the app.
- Fix cycles used: 0 of 3 (the build and the suite were never red).

## Documentation sweep

- Nothing beyond the release documents: each dev had corrected its own.
