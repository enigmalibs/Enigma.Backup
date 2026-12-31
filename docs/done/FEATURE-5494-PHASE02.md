# FEATURE-5494-PHASE02 — Profiles page: list and form dialog

**Branch:** `feature/feature-5494-phase02-profiles-page`
**Run:** feature/2026-12-31-packages-profile-list

## Summary

The Profiles page is now the same searchable list as the chooser. `New…`, `Edit…` and `Duplicate…` open a
form in a dialog over 80 % of the window: the name, then the Input and Output sections. The form stays open
until the profile is saved or its changes are discarded. No drop-down of profiles is left in the app, and the
separate name prompt is gone.

## Files/modules touched

- Created: `ViewModels/ProfileFormViewModel.cs`, `Views/ProfileForm.axaml` + `.cs` (in `src/Enigma.Backup.Desktop/`), `ProfileFormViewModelTests.cs`
- Modified, in `src/Enigma.Backup.Desktop/`: `ViewModels/{ProfilesPageViewModel,ProfileCatalog,ProfileListViewModel,MainWindowViewModel}.cs`, `Services/{IProfileDialogs,ProfileDialogs,IDialogService,DialogService}.cs`, `Hosting/ServiceCollectionExtensions.cs`, `Views/Pages/ProfilesPage.axaml` + `.cs`, `Views/MainWindow.axaml`, `Views/InputsEditor.axaml`
- Deleted: `Views/ProfileNameDialog.axaml` + `.cs`, `ViewModels/ProfileNameDialogViewModel.cs`, `Services/ProfileNameRequest.cs`, `ProfileNameDialogViewModelTests.cs`
- Tests: `Harness`, the two dialog fakes, and the page, catalog, list, editor, window, Backup page, DI and end-to-end tests
- Docs: `README.md`, `CLAUDE.md`, `docs/QA-CHECKLIST.md`, `docs/roadmap.md`, `docs/plan/FEATURE-5494.md`, `docs/done/FEATURE-5494-PHASE01.md` (a row number), this file

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| A search in force when a profile is saved | Kept while it still shows the profile, dropped when it hides it | Editing one of the matches should not undo the search |
| A form without a name | Says *Give the profile a name.* once anything else was entered | A greyed-out Save that does not say why reads as a bug |
| Where the focus goes when a form is reopened | To the field that had it | Escape by accident, then *Cancel*, should cost nothing |
| `ProfilesPageViewModel.StatusText` | Removed | No view showed it |
| The hint under the inputs | "dropped on the window", not "on this page" | The same editor is now in a dialog too |

## Deviations & follow-ups

- After a refused save the focus first went to a button of the form, behind the message: the library focuses
  a main button whenever a dialog opens. `HostProfileDialog` now turns that off, as `HostRunDialog` does.

## Documentation sweep

- README, *Using it*, step 7; QA checklist, §2, 3.1, 3.2, 3.11, 3.13; `CLAUDE.md`: closing a form, the focus.

## Build/test evidence

- Baseline: `docs/done/FEATURE-D02A-PHASE01.md`.
- Debug and Release: 0 warnings, 0 errors; **764 total, 764 passed, 0 failed, 0 skipped** in each.
- Driven in the real `App` on Avalonia's headless platform, 200 profiles, real keys and clicks: edit, rename,
  new, duplicate and delete; invalid and taken names; *Add pattern…* above the form; a save refused by a
  read-only folder, then accepted; every way of leaving a form, with and without changes; both themes and the
  minimum window size. The scenarios of the earlier devs pass again.
- Started in a real X11 window: it shows the page, and SIGTERM ends it in 12 ms.
- Fix budget: 1 cycle used.
