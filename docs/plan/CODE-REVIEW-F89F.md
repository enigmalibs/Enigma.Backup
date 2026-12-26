# CODE-REVIEW-F89F — [Low] Log levels of profile failures

**Status:** TODO
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-f89f-profile-log-levels`, cut from the run-branch tip.
**Run:** review/2026-12-26-solution-review-fixes

## Objective

A profile failure is logged at the level it deserves, with what failed.

## Finding

`LOG-02`, severity **Low**, in [the review of 2026-12-26](../review/2026-12-26-solution.md), which gives
the full reasoning and the recommended fix. Locations at `be2c381`:

- `src/Enigma.Backup.Desktop/ViewModels/ProfilesPageViewModel.cs:416`
- `src/Enigma.Backup.Desktop/ViewModels/ProfileCatalog.cs:87-90`

## Context & constraints

- A taken name is logged as `Error` under "A profile operation failed."; an unreadable profile is not
  logged at reload.

## Steps

1. `TryStoreAsync`: expected outcomes at `Warning`, I/O failures at `Error`, with the operation and the
   profile as placeholders.
2. `ReloadAsync`: `LogWarning(exception, "The profile {Profile} could not be read.", name)`.
3. Tests with the recording logger.

## Acceptance criteria

- Each log line names the operation and the profile.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- What the user is shown (EXC-05).
- Release notes and the version: 1.6.0 is tagged, so both belong to the next release item.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| One item per finding, or one item with 36 phases | An item per finding | The request asks for a roadmap item per issue | The house default for a review, one item with a phase per finding |
| Expected outcomes | Not found, name taken, not a profile, invalid argument | They are the user's ordinary outcomes | Only a taken name |
