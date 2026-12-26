# CODE-REVIEW-1FF5 — [Low] Record the *.Tests naming

**Branch:** `review/code-review-1ff5-tests-naming`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

The house name for a test project is `*.UnitTests`, and both here are `*.Tests`. `CLAUDE.md` gave the name
without saying that it differs on purpose, or where a test of several parts together belongs. It says both.

## Files/modules touched

- Created:
  - `docs/done/CODE-REVIEW-1FF5.md`
- Modified:
  - `CLAUDE.md`
  - `docs/plan/CODE-REVIEW-1FF5.md`
  - `docs/roadmap.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Rename or record | Record | The finding offers both, nothing breaks as it is, and a rename would touch every test file for a suffix |

## Deviations & follow-ups

- None.

## Build/test evidence

- Baseline: the run's, in [CODE-REVIEW-B8A6](CODE-REVIEW-B8A6.md): 591 passed, 0 failed, 0 skipped; 0 warnings.
- After the change: Debug and Release builds with **0 warnings, 0 errors**; the whole suite **669 total, 669 passed, 0 failed, 0 skipped** (Core 299, Desktop 370; both test projects, run side by side).
- No source file changed. Both builds and the whole suite were run all the same.
- Fix budget: 0 cycles used.

## Documentation sweep

- `CLAUDE.md`, *Conventions*, is the change itself.
