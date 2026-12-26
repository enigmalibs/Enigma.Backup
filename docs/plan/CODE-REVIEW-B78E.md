# CODE-REVIEW-B78E — [Medium] One retry/abort/skip helper

**Status:** DONE
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-b78e-error-decision-helper`, cut from the run-branch tip.
**Run:** review/2026-12-26-solution-review-fixes

## Objective

The meaning of Skip, Retry and Abort is written once.

## Finding

`SOLID-01`, severity **Medium**, in [the review of 2026-12-26](../review/2026-12-26-solution.md), which
gives the full reasoning and the recommended fix. Locations at `be2c381`:

- `src/Enigma.Backup.Core/Scanning/InputScanner.cs:193-202`
- `src/Enigma.Backup.Core/Scanning/InputScanner.cs:348-357`
- `src/Enigma.Backup.Core/Scanning/InputScanner.cs:535-545`
- `src/Enigma.Backup.Core/Backups/BackupService.cs:317-326`

## Context & constraints

- Four `switch (decision.Action)` blocks repeat it: three in `InputScanner`, one in `BackupService`.
- `ErrorDecisionPolicy` already owns the sticky answer; Retry is never sticky.

## Steps

1. Add the helper beside `ErrorDecisionPolicy`: ask, then tell the caller to try again or to leave the
   entry out; throw `BackupAbortedException` on Abort; record the `SkippedEntry` on Skip.
2. Use it at the four sites; each keeps its attempt and its error description.
3. Tests for the helper: retry then success, skip recorded once, abort throws with the error, sticky
   answer.

## Acceptance criteria

- No `switch` on `BackupErrorAction` remains outside the helper.
- Every existing scan and backup error test passes unchanged.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- Splitting `InputScanner` (STYLE-02).
- Release notes and the version: 1.6.0 is tagged, so both belong to the next release item.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| One item per finding, or one item with 36 phases | An item per finding | The request asks for a roadmap item per issue | The house default for a review, one item with a phase per finding |
| Shape of the helper | Whatever the four sites can share without a delegate per attempt when one is not needed | The backup site is asynchronous and the scan sites are not | Four overloads |
