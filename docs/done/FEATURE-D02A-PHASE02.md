# FEATURE-D02A-PHASE02 — Enigma.Core 3, MS Extensions 11

**Branch:** `feature/feature-d02a-phase02-core-extensions`
**Run:** feature/2026-12-31-packages-profile-list

## Summary

Enigma.Core moves from 2.0.0 to 3.0.1, and the Microsoft.Extensions packages (Hosting,
DependencyInjection, its abstractions, FileSystemGlobbing) from 10.0.16 to 11.0.1. No code changed: the
factory methods the app calls are now extension methods in the same namespaces, and both majors only needed
a new build.

## Files/modules touched

- Modified: `Directory.Packages.props`, `docs/roadmap.md`, `docs/plan/FEATURE-D02A.md`
- Created: `docs/done/FEATURE-D02A-PHASE02.md`

## Decisions taken at build time

- None.

## Deviations & follow-ups

- `CLAUDE.md` needed nothing more: PHASE01 had already corrected where Enigma.Core comes from.

## Documentation sweep

- README, `CLAUDE.md`, `SECURITY.md`: none of them names a version of these packages.

## Build/test evidence

- Baseline: `docs/done/FEATURE-D02A-PHASE01.md`.
- Debug and Release: 0 warnings, 0 errors; **725 total, 725 passed, 0 failed, 0 skipped** in each, the
  golden 1.0.0 archive included, its fixture untouched.
- `--vulnerable --include-transitive`: nothing, in any of the four projects.
- Release build in a real window: it starts, reads its profile, and `SIGTERM` ends it in 12 ms.
- The three UI scenarios of PHASE01 pass again.
- Fix budget: 0 cycles used.
