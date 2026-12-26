# CODE-REVIEW-1FF5 — [Low] Record the *.Tests naming

**Status:** TODO
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-1ff5-tests-naming`, cut from the run-branch tip.
**Run:** review/2026-12-26-solution-review-fixes

## Objective

The test projects' naming is a recorded choice.

## Finding

`TEST-03`, severity **Low**, in [the review of 2026-12-26](../review/2026-12-26-solution.md), which
gives the full reasoning and the recommended fix. Locations at `be2c381`:

- `tests/Enigma.Backup.Core.Tests/Enigma.Backup.Core.Tests.csproj:9-10`
- `tests/Enigma.Backup.Desktop.Tests/Enigma.Backup.Desktop.Tests.csproj:9-10`
- `tests/Enigma.Backup.Desktop.Tests/Integration/WindowEndToEndTests.cs:35`

## Context & constraints

- The house name is `*.UnitTests`; both projects are `*.Tests`, one with an end-to-end suite under
  `Integration/`.
- The finding offers a rename or a record in `CLAUDE.md`, which already gives the name without the
  reason.

## Steps

1. State in `CLAUDE.md` that `*.Tests` is this repository's convention, why, and where integration tests
   go.

## Acceptance criteria

- `CLAUDE.md` says what the name is, that it diverges on purpose, and where an end-to-end test belongs.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- Renaming the projects.
- Release notes and the version: 1.6.0 is tagged, so both belong to the next release item.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| One item per finding, or one item with 36 phases | An item per finding | The request asks for a roadmap item per issue | The house default for a review, one item with a phase per finding |
| Rename or record | Record | A project's own conventions win; a rename touches every test file for no change in behaviour | Renaming both |
