# FEATURE-D02A-PHASE03 — ZstdSharp.Port 0.9.1

**Branch:** `feature/feature-d02a-phase03-zstdsharp`
**Run:** feature/2026-12-31-packages-profile-list

## Summary

ZstdSharp.Port moves from 0.8.8 to 0.9.1, the move 1.7.0 had held back until it had tests between old and
new archives. It has them now: an archive written by the real 1.7.0 code is checked in as a second golden
fixture, and every run of the suite verifies it and restores it byte for byte. With this, every package is
at its latest version.

## Files/modules touched

- Modified:
  - `Directory.Packages.props`, `CLAUDE.md`, `docs/roadmap.md`, `docs/plan/FEATURE-D02A.md`
  - `tests/Enigma.Backup.Core.Tests/Encryption/GoldenArchiveCompatibilityTests.cs`,
    `TestSupport/GoldenFixture.cs`, `Fixtures/README.md`
- Created:
  - `tests/Enigma.Backup.Core.Tests/Fixtures/Golden_2026-12-31_120000.tar.zst`, its `.sha256`, and
    `source-tree-1.7.0.txt`
  - `docs/done/FEATURE-D02A-PHASE03.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Two test classes or one | The existing two tests, now run for each release's archive | Same question for both; the next fixture is one more line |

## Deviations & follow-ups

- None. The 1.0.0 fixture is untouched.

## Documentation sweep

- `CLAUDE.md` and `Fixtures/README.md`: two archives, and what each one guards.

## Build/test evidence

- Baseline: `docs/done/FEATURE-D02A-PHASE01.md`.
- Debug and Release: 0 warnings, 0 errors; **727 total, 727 passed, 0 failed, 0 skipped** in each (2 added).
- `--outdated` and `--vulnerable --include-transitive`: nothing left to report.
- The fixture's zstd frame has 5 compressed, 1 raw and 2 run-length blocks, counted in its bytes.
- **The other direction, by hand**, with a build of commit `a918f14`: 1.7.0 verifies and restores archives
  written by this build, plain and encrypted, byte for byte. `zstd` 1.6.0 and `tar` read the plain one too.
- A real tree of 403 MB, three runs each, in turn:

  | Build | Time | Archive |
  |---|---|---|
  | 1.7.0 (0.8.8) | 2.2–2.4 s | 143.77–143.78 MB |
  | This one (0.9.1) | 2.2–2.4 s | 143.77 MB |

  Each build restored the other's archive of it, identical to the source.
- Fix budget: 0 cycles used.
