# CODE-REVIEW-1AAC — [Medium] Fewer page dependencies

**Branch:** `review/code-review-1aac-page-dependencies`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

`BackupPageViewModel` and `VerifyRestorePageViewModel` held `IUiDispatcher` only to build the progress
reporter of a run. `RunCoordinator`, which starts every run, now holds it, and hands each operation a
`RunContext` that builds the reporter. `ProfilesPageViewModel` held the store, the catalog and a logger;
the catalog already read the store, and now also writes it: save, rename, delete, import and export, each
with its log line, its failure dialog and the reload that follows a change. The page only decides what to
ask for and what to select.

Constructor dependencies: Backup 7 → 5, Verify & Restore 6 → 5, Profiles 6 → 4, Settings 4 as before.

## Files/modules touched

- Created:
  - `src/Enigma.Backup.Desktop/ViewModels/RunContext.cs`
  - `tests/Enigma.Backup.Desktop.Tests/ViewModels/RunContextTests.cs`
  - `docs/done/CODE-REVIEW-1AAC.md`
- Modified:
  - `docs/plan/CODE-REVIEW-1AAC.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Desktop/ViewModels/BackupPageViewModel.cs`
  - `src/Enigma.Backup.Desktop/ViewModels/ProfileCatalog.cs`
  - `src/Enigma.Backup.Desktop/ViewModels/ProfilesPageViewModel.cs`
  - `src/Enigma.Backup.Desktop/ViewModels/RunCoordinator.cs`
  - `src/Enigma.Backup.Desktop/ViewModels/VerifyRestorePageViewModel.cs`
  - `tests/Enigma.Backup.Desktop.Tests/TestSupport/Harness.cs`
  - `tests/Enigma.Backup.Desktop.Tests/ViewModels/ProfileCatalogTests.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| What an operation is handed | `RunContext`, not the `RunViewModel` | The operation runs on a pool thread; it can report, and it cannot touch UI-bound state |
| Who logs a profile change | `ProfileCatalog`, which makes it | Same messages, now under the catalog's category |

## Deviations & follow-ups

- None against the plan.

## Build/test evidence

- Baseline: the run's, in [CODE-REVIEW-B8A6](CODE-REVIEW-B8A6.md): 591 passed, 0 failed, 0 skipped; 0 warnings.
- After the change: Debug and Release builds with **0 warnings, 0 errors**; the whole suite **609 total, 609 passed, 0 failed, 0 skipped** (Core 274, Desktop 335; both test projects, run side by side).
- 3 tests added: `RunContextTests` (a report reaches the run only through the dispatcher) and two in
  `ProfileCatalogTests` (a change reloads and an export does not; a refused change is said and not made).
  The tests of the Profiles page pass unchanged.
- Fix budget: 0 cycles used.

## Documentation sweep

- `CLAUDE.md` names the seams and the coordinator, and stays right; no change.
