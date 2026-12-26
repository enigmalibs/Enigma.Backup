# CODE-REVIEW-1FF2 — [Low] Measure and trim glob matching

**Status:** DONE
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-1ff2-glob-matching`, cut from the run-branch tip.
**Run:** review/2026-12-26-solution-review-fixes

## Objective

The cost of matching is known, and lowered if it matters.

## Finding

`PERF-04`, severity **Low**, in [the review of 2026-12-26](../review/2026-12-26-solution.md), which
gives the full reasoning and the recommended fix. Locations at `be2c381`:

- `src/Enigma.Backup.Core/Scanning/GlobExcluder.cs:60`
- `src/Enigma.Backup.Core/Scanning/PatternMatcher.cs:54`

## Context & constraints

- `Matcher.Match(string)` builds a result object per entry. The finding is not measured and asks for a
  measurement first.

## Steps

1. Measure the scan of a large generated tree with and without patterns.
2. If matching is a large part of it, pre-filter before `Matcher` without changing any answer, and pin
   that with a test against `Matcher` itself.
3. Otherwise change nothing and record the figures.

## Acceptance criteria

- The done document holds the figures and the decision they led to.
- No pattern gives a different answer.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- Replacing `Matcher`.
- Release notes and the version: 1.6.0 is tagged, so both belong to the next release item.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| One item per finding, or one item with 36 phases | An item per finding | The request asks for a roadmap item per issue | The house default for a review, one item with a phase per finding |
| Threshold for a change | A fifth of the scan's time with patterns | Below it, the extra code costs more than it saves | Always pre-filtering |
