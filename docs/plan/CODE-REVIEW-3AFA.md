# CODE-REVIEW-3AFA — [Low] Size limit on small files

**Status:** TODO
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-3afa-small-file-limit`, cut from the run-branch tip.
**Run:** review/2026-12-26-solution-review-fixes

## Objective

A wrong or swapped file is refused before it is loaded.

## Finding

`SEC-03`, severity **Low**, in [the review of 2026-12-26](../review/2026-12-26-solution.md), which gives
the full reasoning and the recommended fix. Locations at `be2c381`:

- `src/Enigma.Backup.Core/Profiles/ProfileStore.cs:92`
- `src/Enigma.Backup.Core/Profiles/ProfileStore.cs:171`
- `src/Enigma.Backup.Core/Verification/VerificationService.cs:81`
- `src/Enigma.Backup.Desktop/Settings/AppSettingsStore.cs:93`

## Context & constraints

- Profiles, sidecars and settings are read with `ReadAllText`, whatever their size.

## Steps

1. Refuse anything over 1 MiB before reading it, at the four places, with the answers that exist: not a
   profile, unreadable sidecar, defaults with a log line.
2. Tests for each.

## Acceptance criteria

- No file over the limit is read at the four places.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- The archives themselves.
- Release notes and the version: 1.6.0 is tagged, so both belong to the next release item.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| One item per finding, or one item with 36 phases | An item per finding | The request asks for a roadmap item per issue | The house default for a review, one item with a phase per finding |
| The limit | 1 MiB for all | Hundreds of times what these files need | One limit per file kind |
