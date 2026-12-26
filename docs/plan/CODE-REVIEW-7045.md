# CODE-REVIEW-7045 — [Medium] Verify reads the file once

**Status:** DONE
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-7045-verify-once`, cut from the run-branch tip.
**Run:** review/2026-12-26-solution-review-fixes

## Objective

Verifying an encrypted archive costs one read of the file.

## Finding

`PERF-02`, severity **Medium**, in [the review of 2026-12-26](../review/2026-12-26-solution.md), which
gives the full reasoning and the recommended fix. Locations at `be2c381`:

- `src/Enigma.Backup.Desktop/ViewModels/VerifyRestorePageViewModel.cs:134`
- `src/Enigma.Backup.Desktop/ViewModels/VerifyRestorePageViewModel.cs:143`

## Context & constraints

- The page verifies without a password first, which hashes the whole archive, then again with it.

## Steps

1. Add a header-only probe to `IVerificationService` that says whether the archive needs a password.
2. The page probes, asks, then calls `VerifyAsync` once; a cancelled prompt gives the checksum-only
   answer.
3. Tests in Core and in the page's view model.

## Acceptance criteria

- One `VerifyAsync` call for every verification.
- The answers to a wrong, a missing and a right password are those of today.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- The restore, which already asks before reading further.
- Release notes and the version: 1.6.0 is tagged, so both belong to the next release item.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| One item per finding, or one item with 36 phases | An item per finding | The request asks for a roadmap item per issue | The house default for a review, one item with a phase per finding |
| Where the probe lives | `IVerificationService` | It already detects the container | A new service |
