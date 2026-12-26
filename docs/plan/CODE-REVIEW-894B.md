# CODE-REVIEW-894B — [Low] Stale root configuration lines

**Status:** TODO
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-894b-stale-config`, cut from the run-branch tip.
**Run:** review/2026-12-26-solution-review-fixes

## Objective

The root configuration says what it does.

## Finding

`STYLE-04`, severity **Low**, in [the review of 2026-12-26](../review/2026-12-26-solution.md), which
gives the full reasoning and the recommended fix. Locations at `be2c381`:

- `.editorconfig:215-216`
- `Directory.Packages.props:25`

## Context & constraints

- `IDE0055` is `silent` under a comment about another rule; `Microsoft.Extensions.Logging.Abstractions`
  is pinned and unused.

## Steps

1. `IDE0055` to `suggestion`, with a comment that names it.
2. Remove the unused `PackageVersion` and the words that describe it.

## Acceptance criteria

- No project references a missing version, and the build stays at zero warnings.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- Reformatting the code.
- Release notes and the version: 1.6.0 is tagged, so both belong to the next release item.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| One item per finding, or one item with 36 phases | An item per finding | The request asks for a roadmap item per issue | The house default for a review, one item with a phase per finding |
| The unused package | Removed | EXC-04 adds no logger to Core | Referencing it from Core |
