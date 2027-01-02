# FEATURE-5C9D — Password prompt on Enigma editors

**Run:** feature/2027-01-02-enigma-shell-window

## Summary

The two fields of the password prompt are editors of Enigma.Avalonia.Desktop, with their names above them. Two passwords
that differ are said by the second field, in red, as its own error. Every field that takes input is now an editor.

## Files/modules touched

- Modified: `src/Enigma.Backup.Desktop/Views/PasswordDialog.axaml`, `ViewModels/PasswordDialogViewModel.cs`,
  `tests/Enigma.Backup.Desktop.Tests/ViewModels/PasswordDialogViewModelTests.cs`, `docs/QA-CHECKLIST.md`,
  `docs/roadmap.md`, `docs/plan/FEATURE-5C9D.md`
- Created: this file

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| How the field gets its error | `INotifyDataErrorInfo` on the view model | The editor sets `HasValidationError` itself at each change of its text: one bound from outside is lost at the next keystroke |

## Deviations & follow-ups

- The error dialog's read-only details stay a `TextBox`, as planned: that dialog is the same in every Enigma app.
- Fix cycles used: 0 of 3.

## Documentation sweep

- `docs/QA-CHECKLIST.md`: where the mismatch is said (4.4).

## Build/test evidence

- Baseline: `FEATURE-C3D8-PHASE01.md`. Debug and Release, 0 warnings, 0 errors; 948 tests, 943 passed, 0 failed,
  5 skipped (explicit). 1 test is new.
- The real dialog on Avalonia's headless platform: one field for an archive, two for a new one, masked, not copyable; the
  first has the focus; the mismatch shows in the second and goes whichever field is put right; Enter accepts a valid
  password only; after OK and after Escape both fields are empty.
