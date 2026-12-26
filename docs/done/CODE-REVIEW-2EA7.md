# CODE-REVIEW-2EA7 — [Medium] Rolling log file

**Branch:** `review/code-review-2ea7-rolling-log-file`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

The app logged to the console and the debugger only, which an installed build shows to nobody: a backup
that failed last night left nothing to read. `RollingFileLoggerProvider` now writes `Information` and
above to `logs/enigma-backup.log` beside `settings.json`, in at most five files of 1 MiB. Each entry
carries its time, level and category, and an exception is written in full. A start that fails is written
too, by `App` itself.

## Files/modules touched

- Created:
  - `src/Enigma.Backup.Desktop/Logging/RollingFileLoggerProvider.cs`
  - `tests/Enigma.Backup.Desktop.Tests/Logging/RollingFileLoggerProviderTests.cs`
  - `docs/done/CODE-REVIEW-2EA7.md`
- Modified:
  - `CLAUDE.md`
  - `README.md`
  - `docs/QA-CHECKLIST.md`
  - `docs/plan/CODE-REVIEW-2EA7.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Desktop/App.axaml.cs`
  - `src/Enigma.Backup.Desktop/Settings/AppSettingsStore.cs`
  - `src/Enigma.Backup.Desktop/ViewModels/RunCoordinator.cs`
  - `src/Enigma.Backup.Desktop/ViewModels/SettingsPageViewModel.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| How files roll | By size, not one per day as the plan said | The bound is exact, `enigma-backup.log` is always the current file, and an app used once a week keeps months of runs instead of five days |
| When the file is opened | For each entry | A run logs a few lines. The last one before a crash is on disk, and two copies of the app can share the file |
| A log that cannot be written | The line is lost, without a word | The log is where failures are reported; it must never stop a backup |
| A failed start | Written by `App` with a provider of its own | The host whose logging would have written it may be what failed |

## Deviations & follow-ups

- Files roll by size instead of by day (above).
- The Storage card's sentence now says "Your profiles, preferences and logs are kept in …".
- A stray `appsettings.json` in the folder the app is started from can stop it from starting; the check
  below used that on purpose. STYLE-01 (`CODE-REVIEW-3AD8`) fixes it.

## Build/test evidence

- Baseline: the run's, in [CODE-REVIEW-B8A6](CODE-REVIEW-B8A6.md): 591 passed, 0 failed, 0 skipped; 0 warnings.
- After the change: Debug and Release builds with **0 warnings, 0 errors**; the whole suite **616 total, 616 passed, 0 failed, 0 skipped** (Core 274, Desktop 342; both test projects, run side by side).
- 7 tests added in `RollingFileLoggerProviderTests`: an entry's text, an exception in full, the level
  filter, rolling and pruning, two writers, a folder that cannot be made, the default folder.
- Real app, run headless with a config folder of its own: the file holds the start and the outcome of a
  backup after the app has closed, and a start broken on purpose as a `critical` entry with its stack.
- Fix budget: 0 cycles used.

## Documentation sweep

- `README.md`: a paragraph on the log file. `CLAUDE.md`: a new invariant. QA checklist: row 8.16.
