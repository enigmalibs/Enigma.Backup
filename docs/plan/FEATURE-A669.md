# FEATURE-A669 — Release 1.8.0

**Status:** TODO
**Type:** FEATURE
**Branch:** `feature/feature-a669-release-1-8-0`
**Run:** feature/2026-12-31-packages-profile-list

## Objective

Make the repository release-ready at **1.8.0** (`x.y.z → x.(y+1).z`, from 1.7.0), following `docs/RELEASE.md`
and the shape of FEATURE-5C20.

## Context & constraints

- `<Version>` lives in `Directory.Build.props`. Tags are bare; `1.8.0` does not exist.
- It ships FEATURE-D02A, FEATURE-1AB0 and FEATURE-5494. If one is quarantined, the notes describe only what
  is merged into the run branch.
- The linux-x64 zip must be built from Linux, which this host is.

## Steps

1. `Directory.Build.props`: `<Version>1.8.0</Version>`.
2. `RELEASENOTES.md`: a new top section in 1.7.0's shape, every claim checked against the code. Every
   `old → new` package move under *Dependencies*, with the vulnerability scan's result.
3. README: the "What's new" callout and the zip names. `SECURITY.md`: 1.8.x supported, 1.7.x no longer.
4. `docs/QA-CHECKLIST.md`: a "Since 1.8.0" note, 8.13 at `Version 1.8.0`, and a *What was verified for 1.8.0*
   record.
5. Checks: Debug and Release builds, the whole suite, the golden archives, the profile write rule, `--outdated`
   and `--vulnerable`.
6. `./publish.sh`: both zips. Run the extracted Linux one for real.

## Acceptance criteria

- Every place that names the current version says 1.8.0; 1.7.0 is left only in history sections.
- Zero warnings in both configurations, whole suite green.
- Both zips hold exactly two files; the Linux one is executable, runs, and reports 1.8.0.
- The `EBK1` byte and the profile format versions are unchanged, and the notes say so.

## Out of scope

- The merges into `develop` and `main`, the tag, the push and the GitHub release: printed for the maintainer.
- The Windows installer, which only Windows can build. It reads the version, so it needs no edit.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Version | 1.8.0 | The draft's rule. No format breaks, so SemVer agrees | 1.7.1; 2.0.0 |
| Merges and tag | Not done; the commands are printed | The draft for 1.7.0 named them, this one does not, and the run never writes to `develop` or `main` | Doing them as last time |
| Breakdown | One phase | A routine release | Splitting docs from the version |
