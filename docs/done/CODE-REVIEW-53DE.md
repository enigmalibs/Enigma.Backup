# CODE-REVIEW-53DE — [Medium] Cancel test without a clock

**Branch:** `review/code-review-53de-cancel-test-gate`
**Run:** review/2026-12-31-solution-review-fixes

## Summary

The test that a cancellation does not wait for the key derivation relied on a real derivation taking several
seconds, a delay of 100 ms and a limit of two seconds, so a busy machine could fail it. The derivation is now a
seam, `IKeyDerivation`, that the three archive services are given, and the test's own stops at a gate: the
verification has to end while the gate is still closed.

## Files/modules touched

- Created:
  - `docs/done/CODE-REVIEW-53DE.md`
  - `src/Enigma.Backup.Core/Encryption/Argon2idKeyDerivation.cs`
  - `src/Enigma.Backup.Core/Encryption/IKeyDerivation.cs`
- Modified:
  - `docs/plan/CODE-REVIEW-53DE.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Core/Backups/BackupService.cs`
  - `src/Enigma.Backup.Core/Encryption/Ebk1Cipher.cs`
  - `src/Enigma.Backup.Core/Encryption/Ebk1DecryptStream.cs`
  - `src/Enigma.Backup.Core/Encryption/Ebk1EncryptStream.cs`
  - `src/Enigma.Backup.Core/Hosting/ServiceCollectionExtensions.cs`
  - `src/Enigma.Backup.Core/Restoring/RestoreService.cs`
  - `src/Enigma.Backup.Core/Verification/VerificationService.cs`
  - `tests/Enigma.Backup.Core.Tests/Encryption/Ebk1ContainerTests.cs`
  - `tests/Enigma.Backup.Core.Tests/Hosting/ServiceCollectionExtensionsTests.cs`
  - `tests/Enigma.Backup.Core.Tests/TestSupport/Pipeline.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| A hang if the fault comes back | The test has a timeout of a minute | It decides nothing in a run that passes, but without it a regression would block the whole suite |

## Deviations & follow-ups

- The plan asked for no time limit at all in `Ebk1ContainerTests`; see the decision above. No sleep is left.

## Build/test evidence

- Baseline of the run: see [CODE-REVIEW-795F](CODE-REVIEW-795F.md).
- Debug and Release with 0 warnings, 0 errors; **846 total, 841 passed, 0 failed, 5 skipped** (the explicit ones).
- 1 test added, 1 rewritten. In a scratch copy that waits for the derivation on purpose, the rewritten test fails.
- Fix budget: 1 cycle used, for an analyzer rule on tests with a timeout.

## Documentation sweep

- Nothing in `README.md`, `SECURITY.md`, `CLAUDE.md` or `docs/` described the old behaviour.
