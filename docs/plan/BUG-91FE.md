# BUG-91FE — Progress floods the window

**Status:** DONE
**Type:** BUG
**Branch:** `bugfix/bug-91fe-coalesce-progress`
**Run:** feature/2026-12-26-release-1-7-0

## Objective

The window answers a click, Cancel first of all, at any moment of a run, however many files the run has.

## Finding

Found while driving the 1.7.0 release build: the window took five seconds to close during a backup that
was itself over in one. Measured on 60,000 small files, on the real app rendered headless, asking the
window's thread for something at a click's priority every 10 ms (three runs each):

| Build | Archive complete | Outcome shown | Longest wait of a click |
|---|---|---|---|
| 1.6.0 | 1.2–1.4 s | 3.6–5.0 s | 3.6–5.0 s, from the start |
| `develop` at 9833990 | 1.1 s | 5.8–6.0 s | 5.6–5.7 s, from the end of the scan |

`BackupProgressReporter` reports twice per file, and `DispatchedProgress` queues every report for the
window's thread at normal priority, which is above a click's. The archive is written far faster than the
window can show it, so the queue grows and nothing else is served until it is empty.
`CODE-REVIEW-7262` moved the operation off that thread. That freed the scan, and let the reports arrive
faster still.

## Context & constraints

- Core's reports stay as they are: a CLI or a test may want each one, and `BackupProgressReporter` is
  deliberately independent of time.
- `RunViewModel.Report` ignores what arrives once the run is over, so a report still waiting then is lost
  without harm.
- View models never name Avalonia, so the priority goes through `IUiDispatcher`.

## Steps

1. `DispatchedProgress` keeps the latest report only, and has at most one job waiting for the window's
   thread.
2. `IUiDispatcher` gets a member for work that gives way to clicks and repaints, and the progress uses it.
3. Tests: many reports while the thread is busy make one job, which shows the last of them; a report after
   that makes the next one; reports from several threads end on one of the last.
4. Measure again, the same way.

## Acceptance criteria

- On the same 60,000 files, no click waits longer than 100 ms, and the outcome is shown as soon as the
  archive is complete.
- The last progress shown before the outcome is never older than the one the thread last had time for.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- What happens to a run when the window is closed.
- Reporting less often in Core.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Fix it in a release run at all | Yes, before the release | The fixes being released made it worse, and their notes would claim the opposite | A known issue in the notes; a later release |
| Where | In the Desktop, where reports meet the window | The rate a window can show is the window's business | A time-based throttle in Core |
| How | Keep the latest, one job at a time | No timer, no lost last value, and as many updates as the window can take | A fixed number of updates a second |
