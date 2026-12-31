# CODE-REVIEW-DFCD — [High] Cut gzip never looks complete

**Branch:** `review/code-review-dfcd-cut-gzip`
**Run:** review/2026-12-31-solution-review-fixes

## Summary

By default .NET ends a gzip stream that was cut short as if it were whole, so the last file of a damaged
`.tar.gz` was written short and replaced the one on disk. Three checks now stand in the way: the runtime's
strict validation is switched on for every executable of the solution; a file is only moved onto its real name
when all of its bytes have come; and after the last entry the archive is read to its very end, where gzip's
checksum, Zstandard's epilogue and the encrypted container's end marker are.

## Files/modules touched

- Created:
  - `docs/done/CODE-REVIEW-DFCD.md`
  - `tests/Enigma.Backup.Desktop.Tests/RuntimeSwitchTests.cs`
- Modified:
  - `Directory.Build.props`
  - `docs/plan/CODE-REVIEW-DFCD.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Core/Archiving/CompressionStreams.cs`
  - `src/Enigma.Backup.Core/Restoring/EntryRestorer.cs`
  - `src/Enigma.Backup.Core/Restoring/RestoreService.cs`
  - `tests/Enigma.Backup.Core.Tests/Encryption/Ebk1ContainerTests.cs`
  - `tests/Enigma.Backup.Core.Tests/Restoring/RestoreServiceTests.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| How the length check reports | `InvalidDataException`, which `RestoreService` turns into the "damaged or incomplete" message like any other layer's | The restorer does not know the archive's name, and there is one place that words this |
| An encrypted archive that lacks only its end marker | The restore now ends as "incomplete", with every file written | A test had pinned success, because nothing unverified had been read. The marker is there to tell a cut archive from a whole one, and a gzip archive without its end is reported too |

## Deviations & follow-ups

- A tar that lacks its own end marker inside an intact gzip or Zstandard stream still reads as complete. No
  interrupted copy can produce one, only a program that writes such tars.
- An archive reported at its very end has all its files restored, but not the dates and modes of its folders, as
  for any other damaged archive.

## Build/test evidence

- Baseline of the run: see [CODE-REVIEW-795F](CODE-REVIEW-795F.md).
- Both faults were reproduced first: half a gzip stream gave 500,163 of 1,000,000 bytes without an exception.
- Debug and Release with 0 warnings, 0 errors; **797 total, 797 passed, 0 failed, 0 skipped**.
- 8 test cases added: gzip cut inside a file over an existing one, archives lacking their last 1, 8 or 9 bytes, a
  cut tar inside a flawless gzip stream, and the switch in the app's and the tests' runtime configuration.
- `Verify_OfAContainerMissingOnlyItsEndOfStreamMarker_Fails` was red after the first run and now pins the
  decision above.
- Fix budget: 1 cycle used.

## Documentation sweep

- Nothing in `README.md`, `SECURITY.md`, `CLAUDE.md` or `docs/` described the old behaviour.
