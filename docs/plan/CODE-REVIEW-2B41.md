# CODE-REVIEW-2B41 — [Low] Record the blocking bridge

**Status:** DONE
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-2b41-blocking-bridge`, cut from the run-branch tip.
**Run:** review/2026-12-31-solution-review-fixes

## Objective

The one place that blocks on asynchronous code is a recorded exception, and the pipeline provably never takes it.

## Finding

`ASYNC-01`, severity **Low**, in [the review of 2026-12-31](../review/2026-12-31-solution.md), which gives the
full reasoning and the recommended fix. Locations at `64a19f5`:

- `src/Enigma.Backup.Core/Encryption/Blocking.cs:29, 34`
- `src/Enigma.Backup.Core/Encryption/Ebk1EncryptStream.cs:111, 121, 200`
- `src/Enigma.Backup.Core/Encryption/Ebk1DecryptStream.cs:97, 111`

## Context & constraints

- The container streams are internal and wrap a file the services open themselves, so a test cannot put a counting stream around them.
- The bridge runs through `Task.Run`, which the services' callers cannot see.

## Steps

1. `CLAUDE.md`: an invariant for `Blocking`, with the reason and the condition for removing it.
2. A test that an encrypted backup, verification and restore never call a synchronous overload of a container stream.

## Acceptance criteria

- The test fails when a synchronous read or write is added to the pipeline.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- Replacing the bridge.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| How the test sees a synchronous call | Decided when built, on what the public surface allows | The finding's counting stream has no place to go | Opening the internals |
