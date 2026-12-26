# FEATURE-5C20 — Release 1.7.0

**Branch:** `feature/feature-5c20-release-1-7-0`
**Run:** feature/2026-12-26-release-1-7-0

## Summary

The repository is release-ready at **1.7.0**, a minor release by the spec's rule. It ships the 36 fixes of
the review of 2026-12-26 and `BUG-91FE`, found while checking this release's own build.

- `Directory.Build.props`: `<Version>1.7.0</Version>`.
- `Directory.Packages.props`: Microsoft.Extensions.* 10.0.14 → 10.0.16, `xunit.v3` 4.0.3 → 4.0.4.
- `RELEASENOTES.md`: a new top `1.7.0` section. Beside 1.6.0's parts it has *Security*, *Behaviour that
  changes* and *Known issue*, which this release needs.
- README: the callout, the zip names, and that closing the window during a backup is not `Cancel`.
- `SECURITY.md`: 1.7.x is supported, and 1.6.x is not.
- `docs/QA-CHECKLIST.md`: a "Since 1.7.0" note, rows 4.12 and 5.7, 6.2 reworded, 8.13 at `Version 1.7.0`,
  and a *What was verified for 1.7.0* record.

## Files/modules touched

- Modified: `Directory.Build.props`, `Directory.Packages.props`, `RELEASENOTES.md`, `README.md`,
  `SECURITY.md`, `docs/QA-CHECKLIST.md`, `docs/roadmap.md`, `docs/plan/FEATURE-5C20.md`
- Created: `docs/done/FEATURE-5C20.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| How to press the buttons of the extracted app | AT-SPI, the desktop's accessibility tree | No input tool is installed here, and it does not move the user's pointer |
| How to show that the app needs no installed runtime | Run it with `~/.dotnet`, the only one here, hidden by `bwrap` | The nearest thing to a clean machine that this one offers |

## Deviations & follow-ups

- This dev was started, put back to `TODO` while `BUG-91FE` was built, and started again.
- **Still open, none of them new in 1.7.0:**
  - closing the window during a backup leaves the unfinished archive (in the notes as a known issue);
  - a private folder is listable by others until its restore ends (`CODE-REVIEW-CB8C`);
  - a profile file deleted while the list is loading ends in the safety net, not in a message of its own.
- **After this commit**, the run merges its branch into `develop` and `develop` into `main`, tags `1.7.0`
  there, and rebuilds the zips from the tag (plan, step 8).
- **For the maintainer:** push `develop`, `main` and the tag; the QA checklist by hand, all of it on Windows;
  the MSI, on Windows; the GitHub release.

## Build/test evidence

- Baseline: the run's, in [BUG-91FE](BUG-91FE.md): 0 warnings; 722 tests, 722 passed.
- Debug and Release builds: **0 warnings, 0 errors**. The whole suite: **725 total, 725 passed, 0 failed, 0
  skipped** in each, on the updated packages.
- `GoldenArchiveCompatibilityTests` and `ProfileSerializationTests`: 23 of 23, so the `EBK1` byte and the
  profile write rule hold.
- `dotnet list package --vulnerable --include-transitive`: nothing in any of the four projects.
- `./publish.sh`: both zips hold two files. The Linux binary is executable; the Windows one's product version
  is `1.7.0+134b52d…`.
- The extracted Linux app, driven for real: see *What was verified for 1.7.0* in the QA checklist.
- Fix budget: 0 cycles used.
