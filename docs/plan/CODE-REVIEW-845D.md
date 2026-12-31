# CODE-REVIEW-845D — [Low] Unicode forms of a password

**Status:** TODO
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-845d-password-forms`, cut from the run-branch tip.
**Run:** review/2026-12-31-solution-review-fixes

## Objective

The right password opens the archive in whichever Unicode form it was typed.

## Finding

`SEC-03`, severity **Low**, in [the review of 2026-12-31](../review/2026-12-31-solution.md), which gives the
full reasoning and the recommended fix. Locations at `64a19f5`:

- `src/Enigma.Backup.Core/Encryption/Ebk1Cipher.cs:105`

## Context & constraints

- EBK1 version 1 is frozen: writing does not change.
- Each attempt costs a key derivation, about 400 ms, so only forms that differ are tried.

## Steps

1. On the first chunk only: when it does not open, derive the key from the NFC and then the NFD form, where they differ from what was typed, before reporting a wrong password.
2. A damaged archive with a plain ASCII password costs nothing more.
3. Tests: archive written with one form, opened with the other, both ways; no further derivation for ASCII (counted through the seam of TEST-02).

## Acceptance criteria

- Both forms open an archive written with either.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- NFKC and NFKD, which change what a character is.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Normalise when writing | No | The bytes that make the key are part of the frozen format | NFC on write |
