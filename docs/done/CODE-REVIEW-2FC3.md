# CODE-REVIEW-2FC3 — [Medium] Name the side that failed

**Branch:** `review/code-review-2fc3-name-failing-side`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

`BackupService` turned every I/O failure under an entry into "'<input>' became unreadable", so a full
disk blamed whichever file was in flight. `FixedLengthReadStream`, the last place that knows a read from a
write, now reports a failed source itself. Any other I/O failure of the run is said to be the archive's:
"The archive '<output>' could not be written: …". Both are a new public `BackupFailedException`, an
`IOException` whose message is ready to display and whose inner exception is the original.

## Files/modules touched

- Created:
  - `src/Enigma.Backup.Core/Errors/BackupFailedException.cs`
  - `tests/Enigma.Backup.Core.Tests/TestSupport/OpenFile.cs`
  - `docs/done/CODE-REVIEW-2FC3.md`
- Modified:
  - `docs/plan/CODE-REVIEW-2FC3.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Core/Archiving/FixedLengthReadStream.cs`
  - `src/Enigma.Backup.Core/Backups/BackupService.cs`
  - `tests/Enigma.Backup.Core.Tests/Backups/BackupServiceTests.cs`
  - `tests/Enigma.Backup.Desktop.Tests/ViewModels/RunCoordinatorTests.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The exception's visibility | Public, not internal as the plan said | EXC-05 (`CODE-REVIEW-9504`) shows the messages of Core's own exceptions only, and these two are written to be read |
| Where the archive's side is named | Around the whole write, not around one entry | Closing the compressor writes too; on a full disk that last write's exception replaced the first one, and a small backup fails nowhere else |
| An output folder that cannot be created | The same exception, with its own sentence | It is the same failure one step earlier |
| How a test breaks a file that is open | `OpenFile.Break` swaps the descriptor for a write-only one on `/dev/full` | It is the real pipeline on a real "no space left on device". Linux only; the tests are skipped elsewhere |

## Deviations & follow-ups

- `RunCoordinatorTests.ARun_GivesTheCallersThreadBackWhileTheOperationIsStillWorking`, added by PERF-01,
  failed once here: the pool could give the operation the thread the test had just let go of. It now
  waits for the operation to start before it lets go.

## Build/test evidence

- Baseline: the run's, in [CODE-REVIEW-B8A6](CODE-REVIEW-B8A6.md): 591 passed, 0 failed, 0 skipped; 0 warnings.
- After the change: Debug and Release builds with **0 warnings, 0 errors**; the whole suite **621 total, 621 passed, 0 failed, 0 skipped** (Core 279, Desktop 342; both test projects, run side by side).
- 5 test cases added: a source that fails mid-entry and a disk that fills up, each for tar and zip, and
  an output folder that cannot be made. Each checks the message, and that nothing is left behind.
- The corrected test: 12 more runs of its class, 4 at a time, all green.
- Fix budget: 1 cycle used.

## Documentation sweep

- No document described the old message.
