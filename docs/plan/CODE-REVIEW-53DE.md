# CODE-REVIEW-53DE — [Medium] Cancel test without a clock

**Status:** DONE
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-53de-cancel-test-gate`, cut from the run-branch tip.
**Run:** review/2026-12-31-solution-review-fixes

## Objective

The cancellation test proves its point with a gate, not with a stopwatch.

## Finding

`TEST-02`, severity **Medium**, in [the review of 2026-12-31](../review/2026-12-31-solution.md), which gives the
full reasoning and the recommended fix. Locations at `64a19f5`:

- `tests/Enigma.Backup.Core.Tests/Encryption/Ebk1ContainerTests.cs:367-371`

## Context & constraints

- Tests use Core's public surface only: there is no `InternalsVisibleTo`.
- The derivation runs off the caller's thread, is abandoned on cancellation, and its key is then wiped.

## Steps

1. Public `IKeyDerivation` with `Argon2idKeyDerivation`, registered in `AddEnigmaBackupCore` and injected into the three services that open or write a container.
2. The test's derivation blocks on a gate: cancel, assert the verification ended while the gate is still closed, then open it.

## Acceptance criteria

- No sleep and no time limit is left in `Ebk1ContainerTests`.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- Making the algorithm a choice: EBK1 version 1 is Argon2id.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| A public interface, or internals visible to the tests | Public interface | It is how every other seam of Core is made | `InternalsVisibleTo` |
