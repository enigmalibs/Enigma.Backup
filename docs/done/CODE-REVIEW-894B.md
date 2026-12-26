# CODE-REVIEW-894B — [Low] Stale root configuration lines

**Branch:** `review/code-review-894b-stale-config`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

The formatting rule was silent, under a comment about another rule. It is a suggestion again, as in the
house template, with a comment that names it. The central pin of `Microsoft.Extensions.Logging.Abstractions`
is gone, since no project references it.

## Files/modules touched

- Created:
  - `docs/done/CODE-REVIEW-894B.md`
- Modified:
  - `.editorconfig`
  - `Directory.Packages.props`
  - `docs/plan/CODE-REVIEW-894B.md`
  - `docs/roadmap.md`

## Decisions taken at build time

None beyond the plan.

## Deviations & follow-ups

- None. The Desktop still gets the logging abstractions through `Microsoft.Extensions.Hosting`, in the same
  10.0.14.

## Build/test evidence

- Baseline: the run's, in [CODE-REVIEW-B8A6](CODE-REVIEW-B8A6.md): 591 passed, 0 failed, 0 skipped; 0 warnings.
- After the change: Debug and Release builds with **0 warnings, 0 errors**; the whole suite **676 total, 676 passed, 0 failed, 0 skipped** (Core 305, Desktop 371; both test projects, run side by side).
- `dotnet format whitespace --verify-no-changes` finds nothing to change, so the rule has nothing to
  suggest today.
- Fix budget: 0 cycles used.

## Documentation sweep

- Nothing to change.
