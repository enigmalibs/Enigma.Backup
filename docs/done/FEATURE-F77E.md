# FEATURE-F77E — Release 1.9.0

**Branch:** `feature/feature-f77e-release-1-9-0`
**Run:** review/2026-12-31-solution-review-fixes

## Summary

The repository is release-ready at **1.9.0**. It ships the fixes of the 2026-12-31 review: 20 of its 21 findings are
done, and none was quarantined. The last one, CODE-REVIEW-A2F7, recommends no change and is abandoned.

- `Directory.Build.props`: `<Version>1.9.0</Version>`.
- `RELEASENOTES.md`: a new top section, with what older versions make of new archives, and two known issues.
- README: the callout and the zip names. `SECURITY.md`: 1.9.x is supported, and 1.8.x is not.
- `docs/QA-CHECKLIST.md`: a "Since 1.9.0" note, new rows 4.13, 4.14 and 5.9, 8.13 at `Version 1.9.0`, and a
  *What was verified for 1.9.0* record.

## Files/modules touched

- Created:
  - `docs/done/FEATURE-F77E.md`
- Modified:
  - `Directory.Build.props`
  - `README.md`
  - `RELEASENOTES.md`
  - `SECURITY.md`
  - `docs/QA-CHECKLIST.md`
  - `docs/plan/FEATURE-F77E.md`
  - `docs/roadmap.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| What are the zips built from? | Built and driven before this commit, then built again from it | About names the commit it was built from, and that one should be 1.9.0's |
| How is a file picker driven without a hand? | A private session with a stand-in for the desktop's picker | Verify and Restore start with one, and the user's desktop stays untouched |
| Is the review's correction about Zip64 announced? | Under *Compatibility*, and the old section stays as it is | Somebody may have avoided zip for it; the old notes are a record |

## Deviations & follow-ups

- **For the maintainer:** the merges into `develop` and `main`, the tag, the pushes and the GitHub release; the zips
  once more from the tag; the QA checklist by hand, all of it on Windows; the MSI, on Windows.
- **Still open:** closing the window during a backup leaves the unfinished archive, now named `….partial`.
- An encrypted archive of 1.8.0 or earlier that holds a name with a line break can only be restored up to that name.

## Build/test evidence

- Baseline of the run: see [CODE-REVIEW-795F](CODE-REVIEW-795F.md).
- Debug and Release: 0 warnings, 0 errors. Tests: 915 in all, 910 passed, 0 failed, 5 skipped (explicit). Baseline: `docs/done/CODE-REVIEW-795F.md`.
- The five explicit tests, with files of 4.5 and 9 GiB, on a real disk: 5 of 5.
- `dotnet list package`: nothing `--outdated`, nothing `--vulnerable --include-transitive`. No package moved.
- `./publish.sh`: both zips hold two files. The Linux binary is executable; the Windows one's product version is `1.9.0+<commit>`.
- 1.8.0 and 1.9.0 read each other's archives, ten of ten. The extracted Linux app backed up, verified and restored for real: see *What was verified for 1.9.0* in the QA checklist.
- Fix budget: 0 cycles used.

## Documentation sweep

- Nothing beyond the release documents: each dev had corrected its own.
