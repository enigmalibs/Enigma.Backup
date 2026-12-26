# CODE-REVIEW-2EA7 — [Medium] Rolling log file

**Status:** DONE
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-2ea7-rolling-log-file`, cut from the run-branch tip.
**Run:** review/2026-12-26-solution-review-fixes

## Objective

What the app logs can be read after the process has ended.

## Finding

`LOG-01`, severity **Medium**, in [the review of 2026-12-26](../review/2026-12-26-solution.md), which
gives the full reasoning and the recommended fix. Locations at `be2c381`:

- `src/Enigma.Backup.Desktop/App.axaml.cs:56-59`

## Context & constraints

- The only sinks are console and debug, on a `WinExe` started from a launcher.
- Passwords are never logged; that rule is unchanged.

## Steps

1. A small `ILoggerProvider` of the app's own in `Desktop/Logging/`: one file per day under
   `<config>/Enigma.Backup/logs/`, `Information` and above, bounded in size, a few files kept.
2. Writing never throws and never blocks the UI on a slow disk longer than one append; a folder that
   cannot be written disables the sink.
3. Register it in `App.Compose`.
4. Tests: a line written, exceptions in full, the level filter, rolling, pruning, an unwritable folder.
5. Docs: README, `SECURITY.md` if it says what is stored, the QA checklist, `App`'s comment.

## Acceptance criteria

- A run's start and outcome are in the file after the app has closed.
- The number and the size of the files are bounded.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- A logging package, remote logging, a log viewer.
- Release notes and the version: 1.6.0 is tagged, so both belong to the next release item.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| One item per finding, or one item with 36 phases | An item per finding | The request asks for a roadmap item per issue | The house default for a review, one item with a phase per finding |
| Provider | The app's own | About 150 lines, against a new dependency and its licence | Serilog; NReco.Logging.File |
| Bounds | 1 MiB a file, 5 files | Enough for weeks of runs, and small enough to attach to a bug report | Unbounded daily files |
