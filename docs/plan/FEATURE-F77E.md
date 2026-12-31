# FEATURE-F77E — Release 1.9.0

**Status:** DONE
**Type:** FEATURE (single-phase)
**Branch:** `feature/feature-f77e-release-1-9-0`, cut from the run-branch tip.
**Run:** review/2026-12-31-solution-review-fixes

## Objective

Prepare 1.9.0: the version, the documents and the two zips, checked. Merging, tagging and publishing stay with
the maintainer.

## Context & constraints

- `docs/RELEASE.md` is the procedure; the project is an app, so nothing is packed or pushed to NuGet.
- The release carries the fixes of the 2026-12-31 review. Only finished items are announced: a quarantined one
  is not.
- `buildmsi.ps1` cleans the repository and needs Windows: it is not run here.

## Steps

1. `<Version>` 1.9.0 in `Directory.Build.props`.
2. `RELEASENOTES.md`: a 1.9.0 section on top; what a user sees first, what older versions make of new archives,
   and what stays as it was (`EBK1` version 1, the profile format).
3. `README.md` ("What's new", zip names), `SECURITY.md` (supported versions), `docs/QA-CHECKLIST.md` (new
   questions, the setting, the version, what was verified).
4. `dotnet list package --outdated` and `--vulnerable --include-transitive`; non-coupled updates are applied,
   the Avalonia set moves as a unit or stays.
5. Debug and Release builds, the whole suite, `./publish.sh`, and the extracted Linux app run for real: back up,
   verify and restore an untidy tree.

## Acceptance criteria

- Both zips carry 1.9.0 and hold the executable and `app.ico` only.
- The extracted Linux app shows 1.9.0 and completes a backup, a verification and a restore.
- Builds without warnings, the whole suite green, no vulnerable package.

## Out of scope

- Merging to `develop` and `main`, the tag, the push, the GitHub release and the MSI: printed, not run.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| 1.9.0 or 2.0.0 | 1.9.0 | Asked for; both formats stay compatible | 2.0.0 for the changed Core signatures, which no package publishes |
