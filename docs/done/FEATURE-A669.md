# FEATURE-A669 — Release 1.8.0

**Branch:** `feature/feature-a669-release-1-8-0`
**Run:** feature/2026-12-31-packages-profile-list

## Summary

The repository is release-ready at **1.8.0**, a minor release by the spec's rule. It ships the package updates
(FEATURE-D02A), the switch for the exclude patterns (FEATURE-1AB0) and the searchable profiles
(FEATURE-5494). None was quarantined.

- `Directory.Build.props`: `<Version>1.8.0</Version>`.
- `RELEASENOTES.md`: a new top `1.8.0` section, with every package move under *Dependencies*.
- README: the callout and the zip names. `SECURITY.md`: 1.8.x is supported, and 1.7.x is not.
- `docs/QA-CHECKLIST.md`: a "Since 1.8.0" note, 8.13 at `Version 1.8.0`, and a *What was verified for 1.8.0*
  record.

## Files/modules touched

- Modified: `Directory.Build.props`, `RELEASENOTES.md`, `README.md`, `SECURITY.md`, `docs/QA-CHECKLIST.md`,
  `docs/roadmap.md`, `docs/plan/FEATURE-A669.md`
- Created: `docs/done/FEATURE-A669.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| What the zips are built from | Built and driven before this commit, then built again from it | About names the commit it was built from, and that one should be 1.8.0's |
| The known issue of 1.7.0 | Repeated in the notes | It is still there, and somebody may read only the latest section |

## Deviations & follow-ups

- **Still open, none of them new in 1.8.0:** the three points listed in [FEATURE-5C20](FEATURE-5C20.md).
- **For the maintainer:** the merges into `develop` and `main`, the tag, the pushes and the GitHub release;
  the zips once more from the tag; the QA checklist by hand, all of it on Windows; the MSI, on Windows.

## Documentation sweep

- Nothing beyond the release documents: each dev had corrected its own.

## Build/test evidence

- Baseline: `docs/done/FEATURE-D02A-PHASE01.md`.
- Debug and Release builds: **0 warnings, 0 errors**; **764 total, 764 passed, 0 failed, 0 skipped** in each.
- `GoldenArchiveCompatibilityTests` and `ProfileSerializationTests`: 25 of 25, so the `EBK1` byte and the
  profile write rule hold.
- `dotnet list package`: nothing `--outdated`, nothing `--vulnerable --include-transitive`.
- `./publish.sh`: both zips hold two files. The Linux binary is executable; the Windows one's product version
  is `1.8.0+<commit>`.
- The extracted Linux app, driven for real: see *What was verified for 1.8.0* in the QA checklist.
- Fix budget: 0 cycles used.
