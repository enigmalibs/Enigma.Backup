# CODE-REVIEW-CDEF — [High] Pre-1970 dates in a tar

**Branch:** `review/code-review-cdef-pre-1970-dates`
**Run:** review/2026-12-31-solution-review-fixes

## Summary

The finding expected a date before 1970 to end a backup, because the documentation of `TarEntry.ModificationTime`
says the setter throws. It does not on .NET 10.0.3: files and folders from 1920 and 1965 come back with their
dates. The recommended clamp would have replaced right dates with wrong ones, so nothing changed but the tests,
which would fail if a later runtime did what its documentation says.

## Files/modules touched

- Created:
  - `docs/done/CODE-REVIEW-CDEF.md`
- Modified:
  - `docs/plan/CODE-REVIEW-CDEF.md`
  - `docs/roadmap.md`
  - `tests/Enigma.Backup.Core.Tests/Archiving/RoundTripTests.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The file from 1601 | Its copy is compared with the original, not with 1601 | Not every file system stores that year: ext4 with 256-byte inodes starts in 1901 |

## Deviations & follow-ups

- The finding is corrected by a footnote in the roadmap; the report stays as it was written.

## Build/test evidence

- Baseline of the run: see [CODE-REVIEW-795F](CODE-REVIEW-795F.md).
- Debug and Release with 0 warnings, 0 errors; **803 total, 803 passed, 0 failed, 0 skipped**.
- 6 test cases added, all green on the unchanged code, which is their point: `.tar.zst` and `.tar.gz` for 1920 and
  1965, a file from 1601, and a zip, which gives such a file 1980-01-01, the earliest date its format has.
- Fix budget: 0 cycles used.

## Documentation sweep

- Nothing in `README.md`, `SECURITY.md`, `CLAUDE.md` or `docs/` described the old behaviour.
