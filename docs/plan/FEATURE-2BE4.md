# FEATURE-2BE4 — Release 1.10.0

**Status:** TODO
**Type:** FEATURE (single-phase)
**Run:** feature/2027-01-02-enigma-shell-window

## Objective

Prepare 1.10.0: the version, the documents and the two zips, checked. Merging, tagging and publishing stay with the
maintainer.

## Context & constraints

- `docs/RELEASE.md` is the procedure; the project is an app, so nothing is packed or pushed to NuGet.
- Only finished items are announced: a quarantined one is not.
- `buildmsi.ps1` cleans the repository and needs Windows: it is not run here.

## Steps

1. `<Version>` 1.10.0 in `Directory.Build.props`.
2. `RELEASENOTES.md`: a 1.10.0 section on top, with what was not tried (the new window on Windows).
3. `README.md` ("What's new", zip names), `SECURITY.md` (supported versions), `docs/QA-CHECKLIST.md` (the new window,
   the version, what was verified).
4. `dotnet list package --outdated` and `--vulnerable --include-transitive`; non-coupled updates are applied, the
   Avalonia set moves as a unit or stays.
5. Debug and Release builds, the whole suite, `./publish.sh`, and the extracted Linux app run for real.

## Acceptance criteria

- Both zips carry 1.10.0 and hold the executable and `app.ico` only.
- The extracted Linux app opens its window, shows 1.10.0 and completes a backup, a verification and a restore.
- Builds without warnings, the whole suite green, no vulnerable package.

## Out of scope

- Merging to `develop` and `main`, the tag, the push, the GitHub release and the MSI: printed, not run.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| The number | 1.10.0 | `x.y+1.z`, after 1.9.0 | 2.0.0: no format changes |
