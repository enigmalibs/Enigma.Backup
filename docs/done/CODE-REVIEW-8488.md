# CODE-REVIEW-8488 — [High] Archive on disk before success

**Branch:** `review/code-review-8488-archive-on-disk`
**Run:** review/2026-12-31-solution-review-fixes

## Summary

A run used to report success while the archive could still be in the system's memory, so unplugging the drive at
that moment lost it, and a power cut could leave a broken file under a real archive's name. The archive is now
written as `<name>.partial`, flushed to the device, closed, and only then renamed; its checksum file follows,
flushed as well. The run dialog says what it is waiting for in the meantime.

## Files/modules touched

- Created:
  - `docs/done/CODE-REVIEW-8488.md`
- Modified:
  - `CLAUDE.md`
  - `README.md`
  - `docs/plan/CODE-REVIEW-8488.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Core/Archiving/ArchiveNaming.cs`
  - `src/Enigma.Backup.Core/Archiving/Sha256Sidecar.cs`
  - `src/Enigma.Backup.Core/Backups/BackupPhase.cs`
  - `src/Enigma.Backup.Core/Backups/BackupProgressReporter.cs`
  - `src/Enigma.Backup.Core/Backups/BackupService.cs`
  - `src/Enigma.Backup.Desktop/ViewModels/BackupPageViewModel.cs`
  - `tests/Enigma.Backup.Core.Tests/Backups/BackupServiceTests.cs`
  - `tests/Enigma.Backup.Desktop.Tests/ViewModels/BackupPageViewModelRunTests.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Where Cancel stops working | At the rename; what follows takes milliseconds | A finished archive under its real name should not be deleted because of a late click |
| The progress bar while the disk is waited for | Moving without a percentage | Nothing says how long it takes |
| Two runs that want the same name | The partial file holds it, and a name that became an archive in between is given up again | The existing test with four runs at once passes unchanged |

## Deviations & follow-ups

- If something other than this app creates a file under the archive's final name during the run, the run fails
  instead of overwriting it.
- `CLAUDE.md` said "no temp files"; it now says what the partial file is.

## Build/test evidence

- Baseline of the run: see [CODE-REVIEW-795F](CODE-REVIEW-795F.md).
- Debug and Release with 0 warnings, 0 errors; **816 total, 816 passed, 0 failed, 0 skipped**.
- 3 tests added: the names that exist in each phase, another run's partial file left alone, a cancellation while the
  disk is waited for. The run dialog's test also checks the new phase.
- That the bytes reach the device is not tested: it takes a power cut to tell.
- Fix budget: 0 cycles used.

## Documentation sweep

- `README.md`: what closing the window leaves, and the `.partial` name under "What a backup run writes".
- `CLAUDE.md`: the invariant on the single-pass pipeline.
