# CODE-REVIEW-D0F9 — [Medium] Bound and cancel the KDF

**Branch:** `review/code-review-d0f9-bound-kdf`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

An encrypted archive's header could ask for 4 GiB, 10,000 passes, 1,024 lanes and 256 MiB chunks, and got
them as soon as a password was typed; Cancel was only looked at before the derivation began. The limits
are now 1 GiB, 64 passes, 16 lanes and 64 MiB. A cancellation no longer waits for the derivation: the run
ends at once, and the key the abandoned work still produces is wiped.

## Files/modules touched

- Created:
  - `docs/done/CODE-REVIEW-D0F9.md`
- Modified:
  - `CLAUDE.md`
  - `SECURITY.md`
  - `docs/plan/CODE-REVIEW-D0F9.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Core/Encryption/Ebk1Cipher.cs`
  - `src/Enigma.Backup.Core/Encryption/Ebk1Options.cs`
  - `tests/Enigma.Backup.Core.Tests/Encryption/Ebk1ContainerTests.cs`
  - `tests/Enigma.Backup.Core.Tests/TestSupport/Ebk1File.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The limits | Those the finding proposes | All seven tagged releases write 64 MiB, 3 passes, 4 lanes and 1 MiB chunks, far inside them |
| An abandoned derivation | Its key is zeroed when it arrives, and its failure is observed | A key must not outlive the run, and an unobserved failure would reach the safety net's dialog |

## Deviations & follow-ups

- An abandoned derivation still uses one core until it is done: Argon2 cannot be interrupted. The new
  limits are what bounds that.

## Build/test evidence

- Baseline: the run's, in [CODE-REVIEW-B8A6](CODE-REVIEW-B8A6.md): 591 passed, 0 failed, 0 skipped; 0 warnings.
- After the change: Debug and Release builds with **0 warnings, 0 errors**; the whole suite **651 total, 651 passed, 0 failed, 0 skipped** (Core 297, Desktop 354; both test projects, run side by side).
- 6 test cases added: one step beyond each of the four limits is refused, a container at the limit of
  passes and lanes opens, and a verification cancelled during a derivation of several seconds ends at once.
  That last one fails against the old `Ebk1Cipher`.
- `GoldenArchiveCompatibilityTests`, on the archive written by 1.0.0, passes unchanged.
- Fix budget: 0 cycles used.

## Documentation sweep

- `SECURITY.md`: a paragraph on the limits. `CLAUDE.md`: they are not part of the frozen layout.
