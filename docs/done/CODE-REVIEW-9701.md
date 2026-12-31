# CODE-REVIEW-9701 — [Medium] Padded file is not a success

**Branch:** `review/code-review-9701-content-warnings`
**Run:** review/2026-12-31-solution-review-fixes

## Summary

A backup in which a file had shrunk and was padded with zeros, or whose pattern matched nothing, ended as "Done"
with a green check. Core now says which warnings are about the contents, and `BackupResult.IsComplete` whether
the archive holds all that can be expected. The outcome is amber when it does not, says so in its first sentence,
and gives its warnings the same heading colour as what was left out.

## Files/modules touched

- Created:
  - `docs/done/CODE-REVIEW-9701.md`
  - `tests/Enigma.Backup.Core.Tests/Backups/BackupResultTests.cs`
- Modified:
  - `docs/plan/CODE-REVIEW-9701.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Core/Backups/BackupResult.cs`
  - `src/Enigma.Backup.Core/Backups/BackupWarning.cs`
  - `src/Enigma.Backup.Core/Scanning/ScanWarning.cs`
  - `src/Enigma.Backup.Desktop/ViewModels/RunSummary.cs`
  - `src/Enigma.Backup.Desktop/Views/RunView.axaml`
  - `tests/Enigma.Backup.Desktop.Tests/ViewModels/RunSummaryTests.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| A folder link that was not followed, and the output folder left out | Still a success | The app never follows folder links and never archives its own output, whatever the run; amber every time would teach people to ignore it |

## Deviations & follow-ups

- None.

## Build/test evidence

- Baseline of the run: see [CODE-REVIEW-795F](CODE-REVIEW-795F.md).
- Debug and Release with 0 warnings, 0 errors; **843 total, 838 passed, 0 failed, 5 skipped** (the explicit ones).
- 5 tests added. Two list every kind of warning, so a new kind fails until somebody has decided which it is.
- Fix budget: 0 cycles used.

## Documentation sweep

- Nothing to change: line 9.9 of `docs/QA-CHECKLIST.md` already expected amber for a pattern that matches nothing.
