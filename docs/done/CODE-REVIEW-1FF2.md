# CODE-REVIEW-1FF2 — [Low] Measure and trim glob matching

**Branch:** `review/code-review-1ff2-glob-matching`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

Every scanned path was handed to `Matcher`, which builds a small directory tree for each one. Measured, that
was about half of a scan with excludes. Most globs contain a text that any match has to contain, such as
`.tmp` for `**/*.tmp`, so a path without one of those texts is now ruled out first.

## Files/modules touched

- Created:
  - `src/Enigma.Backup.Core/Scanning/GlobMatcher.cs`
  - `tests/Enigma.Backup.Core.Tests/Scanning/GlobMatchingTests.cs`
  - `docs/done/CODE-REVIEW-1FF2.md`
- Modified:
  - `docs/plan/CODE-REVIEW-1FF2.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Core/Scanning/GlobExcluder.cs`
  - `src/Enigma.Backup.Core/Scanning/PatternMatcher.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Whether to do it | Yes | Matching took 21 to 54 % of the scan, over the fifth that the plan sets as the limit |
| How to look for the texts | `SearchValues<string>` | It looks for all of them in one pass, with the same two comparisons as the matcher |
| Where it lives | One internal class, `GlobMatcher` | The excludes and the pattern inputs need the same thing |

## Deviations & follow-ups

- None. What it saves is about 0.1 to 0.2 s for 50,000 entries that are already in the disk cache; a first
  scan of a disk is dominated by reading it.

## Build/test evidence

- Baseline: the run's, in [CODE-REVIEW-B8A6](CODE-REVIEW-B8A6.md): 591 passed, 0 failed, 0 skipped; 0 warnings.
- After the change: Debug and Release builds with **0 warnings, 0 errors**; the whole suite **722 total, 722 passed, 0 failed, 0 skipped** (Core 351, Desktop 371; both test projects, run side by side).
- Median of 7 scans in a Release build, on a generated tree (60,301 entries) and the NuGet cache (50,350).
- No pattern: 107 and 173 ms before, 107 and 172 ms after.
- One exclude: 195 and 302 ms before, 108 and 173 ms after.
- Five excludes: 232 and 374 ms before, 105 and 178 ms after. Allocated: 364 and 553 MB before, 35 and
  78 MB after.
- A pattern input `**/*.dll`: 136 and 270 ms before, 77 and 186 ms after.
- 40 million random questions, with and without case, gave the same answers as `Matcher`. A first run
  had found one glob that was read wrongly, `**.*`, which is now handled and has a test.
- 46 test cases added, comparing what the scan selects with what `Matcher` says by itself. Without
  the rule for `*.*` and `**.*`, or the one for a glob that requires no text, some of them fail.
- Fix budget: 0 cycles used.

## Documentation sweep

- `CLAUDE.md`, *A pattern input is a rule*: checked, and still right.
