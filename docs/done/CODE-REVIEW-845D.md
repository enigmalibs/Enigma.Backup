# CODE-REVIEW-845D — [Low] Unicode forms of a password

**Branch:** `review/code-review-845d-password-forms`
**Run:** review/2026-12-31-solution-review-fixes

## Summary

An `é` is one code point on most keyboards and an `e` followed by an accent on others. The key was made from the
bytes as typed, so a right password was refused when it came from the other kind. When the first chunk of an
archive does not open, the composed and then the decomposed form of the password are now tried too. Only forms that
differ from what was typed cost a key derivation, so a plain ASCII password costs nothing more. What is written has
not changed.

## Files/modules touched

- Created:
  - `docs/done/CODE-REVIEW-845D.md`
  - `src/Enigma.Backup.Core/Encryption/StringExtensions.cs`
  - `tests/Enigma.Backup.Core.Tests/Encryption/PasswordFormTests.cs`
- Modified:
  - `docs/plan/CODE-REVIEW-845D.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Core/Encryption/Ebk1DecryptStream.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| When is the first chunk opened? | While the stream is made, not on its first read | The password is needed until then, and this way no object has to keep it |
| A password that is no valid Unicode? | It has no other form, and is only tried as typed | Normalising it throws, and that must not replace the message about a wrong password |

## Deviations & follow-ups

- None.

## Build/test evidence

- Baseline of the run: see [CODE-REVIEW-795F](CODE-REVIEW-795F.md).
- Debug and Release: 0 warnings, 0 errors. Tests: 901 in all, 896 passed, 0 failed, 5 skipped. Baseline: `docs/done/CODE-REVIEW-795F.md`.
- No fix cycle. The new tests count the derivations: archives written in either form, opened with composed, decomposed and mixed text, by a check and by a restore; wrong passwords with and without accents; damage after the first chunk, which is not taken for a wrong password.

## Documentation sweep

- Nothing in `README.md`, `SECURITY.md`, `CLAUDE.md` or `docs/` described the old behaviour.
