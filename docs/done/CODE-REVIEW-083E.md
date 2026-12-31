# CODE-REVIEW-083E — [Medium] Split ProfileEditorViewModel

**Branch:** `review/code-review-083e-split-profile-editor`
**Run:** review/2026-12-31-solution-review-fixes

## Summary

`ProfileEditorViewModel` was 501 lines and did four things. The input list and the exclude patterns are now classes
of their own, `InputsEditorViewModel` and `ExcludesEditorViewModel`, each with its own view and its own tests. The
editor keeps the output folder, the options, the dirty state and the mapping to a profile, in 214 lines.

## Files/modules touched

- Created:
  - `docs/done/CODE-REVIEW-083E.md`
  - `src/Enigma.Backup.Desktop/ViewModels/ExcludesEditorViewModel.cs`
  - `src/Enigma.Backup.Desktop/ViewModels/InputsEditorViewModel.cs`
  - `src/Enigma.Backup.Desktop/Views/ExcludesEditor.axaml`
  - `src/Enigma.Backup.Desktop/Views/ExcludesEditor.axaml.cs`
  - `tests/Enigma.Backup.Desktop.Tests/ViewModels/ExcludesEditorViewModelTests.cs`
  - `tests/Enigma.Backup.Desktop.Tests/ViewModels/InputsEditorViewModelTests.cs`
- Modified:
  - `docs/plan/CODE-REVIEW-083E.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Desktop/ViewModels/BackupPageViewModel.cs`
  - `src/Enigma.Backup.Desktop/ViewModels/ProfileEditorViewModel.cs`
  - `src/Enigma.Backup.Desktop/ViewModels/ProfilesPageViewModel.cs`
  - `src/Enigma.Backup.Desktop/Views/InputsEditor.axaml`
  - `src/Enigma.Backup.Desktop/Views/InputsEditor.axaml.cs`
  - `src/Enigma.Backup.Desktop/Views/Pages/BackupPage.axaml`
  - `src/Enigma.Backup.Desktop/Views/ProfileForm.axaml`
  - `tests/Enigma.Backup.Desktop.Tests/Integration/WindowEndToEndTests.cs`
  - `tests/Enigma.Backup.Desktop.Tests/TestSupport/Harness.cs`
  - `tests/Enigma.Backup.Desktop.Tests/ViewModels/BackupPageViewModelProfileModeTests.cs`
  - `tests/Enigma.Backup.Desktop.Tests/ViewModels/BackupPageViewModelRunTests.cs`
  - `tests/Enigma.Backup.Desktop.Tests/ViewModels/MainWindowViewModelTests.cs`
  - `tests/Enigma.Backup.Desktop.Tests/ViewModels/ProfileEditorViewModelTests.cs`
  - `tests/Enigma.Backup.Desktop.Tests/ViewModels/ProfileFormViewModelTests.cs`
  - `tests/Enigma.Backup.Desktop.Tests/ViewModels/ProfilesPageViewModelTests.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The exclude patterns in the view | A view of its own, `ExcludesEditor`, below `InputsEditor` | A view then has one view model, and one `x:DataType` |
| The old names, such as `editor.AddInputs` | Gone, callers use `editor.Inputs.AddPaths` | Forwarding members would have kept the class as wide as it was |

## Deviations & follow-ups

- None.

## Build/test evidence

- Baseline of the run: see [CODE-REVIEW-795F](CODE-REVIEW-795F.md).
- Debug and Release with 0 warnings, 0 errors; **851 total, 846 passed, 0 failed, 5 skipped** (the explicit ones).
- The tests moved with the code. New: one for each kind of edit that has to mark a profile as changed.
- The real window, run without a screen before and after the split: a pattern typed and added with Enter, an input
  removed, the profile saved. The file written was right, and five screenshots were identical to the byte.
- Fix budget: 0 cycles used.

## Documentation sweep

- Nothing in `README.md`, `SECURITY.md`, `CLAUDE.md` or `docs/` described the old behaviour.
