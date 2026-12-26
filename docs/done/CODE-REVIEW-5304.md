# CODE-REVIEW-5304 — [Medium] Editor factory, singleton shell

**Branch:** `review/code-review-5304-editor-factory`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

The three profile editors were only distinct because `ProfileEditorViewModel` happened to be registered
as transient, and a `ReferenceEquals` guard in one constructor covered one pair of them. The container now
offers a `Func<ProfileEditorViewModel>` and no editor at all: the Backup page makes its two, the Profiles
page its one. The guard is gone. `MainWindow` and `MainWindowViewModel` are singletons, as there is one of
each for the app's lifetime.

## Files/modules touched

- Created:
  - `docs/done/CODE-REVIEW-5304.md`
- Modified:
  - `docs/plan/CODE-REVIEW-5304.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Desktop/Hosting/ServiceCollectionExtensions.cs`
  - `src/Enigma.Backup.Desktop/ViewModels/BackupPageViewModel.cs`
  - `src/Enigma.Backup.Desktop/ViewModels/ProfilesPageViewModel.cs`
  - `tests/Enigma.Backup.Desktop.Tests/Hosting/ServiceCollectionExtensionsTests.cs`
  - `tests/Enigma.Backup.Desktop.Tests/TestSupport/Harness.cs`
  - `tests/Enigma.Backup.Desktop.Tests/ViewModels/BackupPageViewModelProfileModeTests.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Is the editor itself still registered | No | With only the factory in the container, no later change of lifetime can make two pages share an editor. A test pins that it cannot be resolved |
| How the factory builds one | `ActivatorUtilities.CreateInstance` | Its dependencies still come from the container |

## Deviations & follow-ups

- None against the plan.

## Build/test evidence

- Baseline: the run's, in [CODE-REVIEW-B8A6](CODE-REVIEW-B8A6.md): 591 passed, 0 failed, 0 skipped; 0 warnings.
- After the change: Debug and Release builds with **0 warnings, 0 errors**; the whole suite **606 total, 606 passed, 0 failed, 0 skipped** (Core 274, Desktop 332; both test projects, run side by side).
- `ViewsAndViewModelsArePerConsumer`, which pinned the old lifetimes, is replaced by
  `TheShellIsOneWindowWithOneViewModel` and `EveryEditorIsANewOne`. The test of the resolved shell now
  compares all three editors. `TheConstructor_RefusesOneEditorForBothJobs` tested the guard; it becomes
  `ThePage_KeepsAnEditorForEachJob`.
- Fix budget: 1 cycle used. The first build failed on the guard's test, which called the old constructor.

## Documentation sweep

- `CLAUDE.md` and the README say nothing about these lifetimes; no change.
