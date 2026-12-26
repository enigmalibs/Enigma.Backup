# FEATURE-5C20 — Release 1.7.0

**Status:** DONE
**Type:** FEATURE
**Branch:** `feature/feature-5c20-release-1-7-0`
**Run:** feature/2026-12-26-release-1-7-0

## Objective

Make the repository release-ready at **1.7.0**, then merge the work branch into `develop`, merge
`develop` into `main`, and tag `1.7.0` where `main` is. FEATURE-63B5 (1.6.0) is the template, with
`docs/RELEASE.md` and the `dotnet-release` skill. The spec's rule is `x.y.z → x.(y+1).z`, so 1.6.0
becomes 1.7.0.

## Context & constraints

- `<Version>1.6.0</Version>` lives in `Directory.Build.props`. Tags are bare and lightweight (`1.0.1` …
  `1.6.0`), and `1.7.0` exists neither here nor on the remote.
- **What 1.7.0 ships is the 36 fixes of the review of 2026-12-26** (`CODE-REVIEW-*`, merged into
  `develop` by 9833990). Their plans left the release notes and the version to this item. The notes
  describe what a user can notice; the internal ones (splits, naming, dependencies between classes) get
  one line.
- The fixes already updated `README.md` (the log file), `SECURITY.md` (the limits on an archive's
  header) and the QA checklist (8.16).
- **The draft asks for the merges and the tag**, which the vibe rules otherwise leave to the user. Those
  three are named in it, so the run does them, locally and last. It pushes nothing and deletes no
  branch.
- **`BUG-91FE` comes first.** Checking the release build showed that the window still freezes during a
  backup of many small files, and for longer than in 1.6.0. The notes cannot announce a responsive window
  before that is fixed.
- `docs/RELEASE.md` §1 lists the pre-release checks. The linux-x64 zip must be built from Linux, which
  this host is.
- The Avalonia set (with `Enigma.Avalonia.Desktop`) moves only as a unit.

## Steps

1. `Directory.Build.props`: `<Version>1.7.0</Version>`.
2. `Directory.Packages.props`: the patch updates, Microsoft.Extensions.* 10.0.14 → 10.0.16 and
   `xunit.v3` 4.0.3 → 4.0.4.
3. `RELEASENOTES.md`: a new top `1.7.0` section in 1.6.0's shape. Every claim is checked against the
   code, and the behaviour that changes for somebody is said as such.
4. README: the "What's new in 1.7.0" callout and the **Installing** zip names. `SECURITY.md`: 1.7.x is
   supported, 1.6.x no longer is.
5. `docs/QA-CHECKLIST.md`: a "Since 1.7.0" note, rows for what the fixes made checkable by hand, 8.13 at
   `Version 1.7.0`, and a *What was verified for 1.7.0* record.
6. Checks: Debug and Release builds, the whole suite, `GoldenArchiveCompatibilityTests` (the `EBK1`
   byte), `ProfileSerializationTests` (the profile write rule), the vulnerability scan.
7. `./publish.sh`: both zips, two files each. Run the extracted Linux one for real: a backup, a verify, a
   restore, About.
8. Once the dev is `DONE` and in the run branch: `git merge --no-ff` the run branch into `develop`, then
   `develop` into `main`, with git's default messages as every release before. Check that the tree of
   `main` is the tree that was tested, then `git tag 1.7.0` on `main`. Rebuild both zips from the tag.

## Acceptance criteria

- Every place that names the current version says 1.7.0. No stale 1.6.0 is left outside the history
  sections and the records of what 1.6.0 introduced.
- The `1.7.0` notes cover every fix a user can notice, each dependency that moved or was held back, and
  the scan's result.
- Debug and Release builds have zero warnings, and the whole suite passes.
- Both zips hold exactly two files, and the Linux one is executable, runs, and reports 1.7.0.
- `develop` contains the run branch, `main` contains `develop`, the tag `1.7.0` is on `main`'s merge
  commit, and the three trees are identical.
- Nothing is pushed. If the dev is quarantined, nothing is merged and nothing is tagged.

## Out of scope

- Pushing the branches and the tag, and creating the GitHub release: the maintainer's.
- The Windows installer: `buildmsi.ps1` runs on Windows only. It reads the version, so it needs no edit.
- Fixing anything new, bar `BUG-91FE`. What the review's run found and did not fix is recorded, not built.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Version | 1.7.0 | The spec's rule. It adds a log file and changes some behaviour, and no format breaks, so SemVer agrees | 1.6.1; 2.0.0 |
| "The work branch" | This run's branch | The branch of the 36 fixes is already in `develop` (9833990) | Merging `review/2026-12-26-…` again, which would do nothing |
| The merges and the tag, which the vibe rules forbid | Done by the run, locally, after every check | The draft names all three. A specific request wins over the command's general rule | Printing them for the user to run |
| Push | Not done | The draft does not ask for it, and it is the one step that cannot be taken back | Pushing `develop`, `main` and the tag |
| ZstdSharp.Port 0.8.8 → 0.9.1 | Held back | It ports a new zstd (1.6.0), the code that writes and reads every default backup. In a 0.x version, a minor can break. That deserves an item with old-and-new round trips of its own | Applying it with the patches |
| Microsoft.Extensions.* 11.0.1 | Held back, 10.0.16 applied | A major of the .NET 11 line; the app targets .NET 10 (1.6.0's decision) | 11.0.1; staying on 10.0.14 |
| Avalonia 12.1.4 → 12.2.2 | Held back as a unit | Enigma.Avalonia.Desktop 1.3.0 is still its latest and is built against 12.1.4 | Bumping Avalonia alone |
| The archive left behind when the window is closed during a backup | A *Known issue* in the notes | It was so before this release and is not in the review, but the notes speak of what an interrupted run leaves, and would mislead without it | Fixing it here; leaving it out |
| The freeze found while checking the release build | Fixed first, as `BUG-91FE` | The fixes this release ships made it longer, and it is small | Releasing with it and saying so |
| Breakdown | One phase | A routine release | Splitting docs from the version |
