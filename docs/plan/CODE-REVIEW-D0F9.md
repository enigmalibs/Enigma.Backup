# CODE-REVIEW-D0F9 — [Medium] Bound and cancel the KDF

**Status:** TODO
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-d0f9-bound-kdf`, cut from the run-branch tip.
**Run:** review/2026-12-26-solution-review-fixes

## Objective

A crafted archive cannot make the app allocate gigabytes or compute for hours, and Cancel works during
the key derivation.

## Finding

`SEC-01`, severity **Medium**, in [the review of 2026-12-26](../review/2026-12-26-solution.md), which
gives the full reasoning and the recommended fix. Locations at `be2c381`:

- `src/Enigma.Backup.Core/Encryption/Ebk1Options.cs:61`
- `src/Enigma.Backup.Core/Encryption/Ebk1Options.cs:64`
- `src/Enigma.Backup.Core/Encryption/Ebk1Options.cs:67`
- `src/Enigma.Backup.Core/Encryption/Ebk1Options.cs:49`
- `src/Enigma.Backup.Core/Encryption/Ebk1Header.cs:159-161`
- `src/Enigma.Backup.Core/Encryption/Ebk1Header.cs:173`
- `src/Enigma.Backup.Core/Encryption/Ebk1Cipher.cs:71-93`

## Context & constraints

- The read bounds are 4 GiB, 10,000 passes, 1,024 lanes and 256 MiB chunks; the token is only checked
  before the work starts.
- Reader limits are not part of the frozen `EBK1` layout. Released builds only ever wrote the defaults:
  64 MiB, 3 passes, 4 lanes, 1 MiB.

## Steps

1. Lower the bounds to 1 GiB, 64 passes, 16 lanes and 64 MiB chunks.
2. Await the derivation with `.WaitAsync(cancellationToken)`.
3. Tests: one past each bound is refused, each bound is accepted by the header, a cancelled derivation
   ends at once.
4. Docs that state the bounds follow.

## Acceptance criteria

- The golden archive still opens.
- Cancel during a derivation ends the run without waiting for it.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- The version byte and the layout, which do not change.
- Release notes and the version: 1.6.0 is tagged, so both belong to the next release item.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| One item per finding, or one item with 36 phases | An item per finding | The request asks for a roadmap item per issue | The house default for a review, one item with a phase per finding |
| Same bounds for writing and reading | Yes, as today | An archive this build writes must be one it can read | Separate limits |
