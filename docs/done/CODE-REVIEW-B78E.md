# CODE-REVIEW-B78E — [Medium] One retry/abort/skip helper

**Branch:** `review/code-review-b78e-error-decision-helper`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

Four places asked the user about an unreadable entry and then spelled out the same `switch` on the
answer. `ErrorDecisionPolicy.AskToRetryAsync` now asks and carries the answer out: `true` to try again,
`false` once the entry is listed as skipped, `BackupAbortedException` on Abort. The three scan loops and
the archive writer keep their own attempt and their own description of the failure.

## Files/modules touched

- Created:
  - `tests/Enigma.Backup.Core.Tests/Errors/ErrorDecisionPolicyTests.cs`
  - `docs/done/CODE-REVIEW-B78E.md`
- Modified:
  - `docs/plan/CODE-REVIEW-B78E.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Core/Backups/BackupService.cs`
  - `src/Enigma.Backup.Core/Errors/ErrorDecisionPolicy.cs`
  - `src/Enigma.Backup.Core/Scanning/InputScanner.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Shape of the helper | A method that answers "try again?", called inside each loop | It fits the synchronous attempts of the scan and the file open of the backup alike, without a delegate per attempt |
| Visibility | Public, on the class that is already public | It can be tested directly, and another caller of the policy gets the same meaning |

## Deviations & follow-ups

- None against the plan.

## Build/test evidence

- Baseline: the run's, in [CODE-REVIEW-B8A6](CODE-REVIEW-B8A6.md): 591 passed, 0 failed, 0 skipped; 0 warnings.
- After the change: Debug and Release builds with **0 warnings, 0 errors**; the whole suite **605 total, 605 passed, 0 failed, 0 skipped** (Core 274, Desktop 331; both test projects, run side by side).
- 6 tests added in `ErrorDecisionPolicyTests`, which had no tests of its own. Every scan and backup error
  test passes unchanged.
- `grep` finds no `switch` on `BackupErrorAction` in Core outside the policy.
- Fix budget: 0 cycles used.

## Documentation sweep

- Nothing in the README, `CLAUDE.md` or the QA checklist describes the four sites; no change.
