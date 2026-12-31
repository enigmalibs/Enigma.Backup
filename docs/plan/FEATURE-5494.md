# FEATURE-5494 — Profiles in a searchable list

**Status:** IN PROGRESS
**Type:** FEATURE (multi-phase — 2 phases)
**Branch (per phase, at build time):** `feature/feature-5494-phaseNN-<slug>`, one branch per phase, cut from the run-branch tip.
**Run:** feature/2026-12-31-packages-profile-list

## Objective

With many profiles, a drop-down is a poor way to find one, on the Backup page and on the Profiles page alike.
Both get the same searchable list with a summary of the selected profile:

- **Backup**: a button opens it in a large dialog, 80 % of the window's width and height. Choosing a profile
  shows its name on the page.
- **Profiles**: it is the page. Adding, editing or duplicating a profile opens a dialog of the same size with
  the form.

## Context & constraints

- `ProfileCatalog` is the one list of profiles; both pages follow its `Reloaded`. Its `Names` is updated in
  place because drop-downs are bound to it. Once none is, that code has no reason left.
- `BackupPageViewModel` shows the chosen profile through `FromProfile` and three `Summary*` properties.
- `ProfilesPageViewModel` holds one long-lived `Editor` beside a profile bar with seven buttons.
- **A dialog raised from inside another on the question host waits for itself forever** (`DialogTurns`). The
  form raises questions: *Add pattern…*, *Discard the changes?*, a refused save. So it cannot be on the
  question host. It needs a host of its own **below** it, as the run dialog has.
- **The library's dialog closes itself on any button, on Escape and on a click outside**, with no way to
  refuse. `RunDialog` reopens it in the same call. The form needs the same: a save that fails and an edit not
  yet saved both keep it open.
- The dialog's content sits in a `ScrollViewer`, which gives it unlimited height. A list that scrolls by
  itself under a fixed search box must take its height from that viewer's viewport.
- View models never name Avalonia; the library's services are used only inside `Desktop/Services/`; every
  dialog content takes the focus; Desktop tests are headless.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| The draft's idea, or another | The draft's, plus a search box | It fits the app, and typing part of a name is what makes a long list quick | A drop-down with search (no room for a summary); folders or tags for profiles (a format change) |
| What the search looks at | Name, inputs and output folder; every word must match, in any case | "the one that backs up Photos" is as common a way to look as the name | The name only |
| One list or two | One view (`ProfileBrowser`) and one view model (`ProfileListViewModel`) for both places | One thing to learn, one to test | A list per page |
| Which profile is selected after a search | The one selected if it still matches, else the first match | Type, Enter, done | No selection |
| Where the dialogs are drawn | A third host, `HostProfileDialog`, below the run and question hosts, behind a new seam `IProfileDialogs` | See the constraints | The question host (deadlock); a real window (the app has none since 1.1.0) |
| 80 % of what | Of the window, and never less than 640 × 520 as far as the window allows | At the minimum window size, 80 % leaves too little for a list beside a summary | 80 % strictly |
| Naming a profile | A **Name** field at the top of the form, checked as it is typed | The form then holds everything a profile is; the separate name prompt goes | A prompt after Save |
| Rename… | Dropped as a button: change the name in the form | One button less, nothing lost | Keeping both |
| Save as… | Becomes **Duplicate…**: the form opens on a copy, named "… copy" | The same result, said for a list | Dropping it |
| Saving under a new name | The store saves the contents under the old name, then renames | Whichever step fails, the profile still exists under one name and the form still knows which | Rename, then save; a new store operation |
| Closing the form with unsaved edits | Asks *Discard the changes?*; without edits it closes at once | Escape and a click outside are easy to do by accident on a large form | Discarding (as switching profiles did); always asking |
| Enter in the form | Does not save | The form is long and its first field is the name: Enter would save a profile with nothing in it | Enter saves |
| Files dropped on the Profiles page | Go to the open form; refused while there is none | Only the form has a list to add to | Opening a new form with them |
| The first profile chosen by itself on the Backup page | Kept | It is today's behaviour, and right for somebody with one profile | Remembering the last one used (not asked) |

---

## PHASE01 — Choose a profile in a dialog

**Status:** DONE

### Steps

1. `ViewModels/ProfileSummary.cs`: what a profile holds, as text — name, one line for the list, the lead
   sentence, items, excludes, output folder, compression, encryption — made from a `BackupProfile`, with
   `Matches(search)`. It takes over `BackupPageViewModel.Summarize`.
2. `ViewModels/ProfileListViewModel.cs` over `ProfileCatalog`: `SearchText`, `Items`, `Selected`, the count
   ("3 of 27 profiles"), what to say when the list is empty, `Show(name)` (clears the search and selects) and
   `MoveSelection(offset)`. It follows `Reloaded`, and a view that pushes a null selection while its items
   change does not lose the selection.
3. `ViewModels/ProfileChooserViewModel.cs` (`DialogViewModel`): the list, `ChooseCommand`, `Result`.
4. Views: `ProfileContents` (lead, items, excludes; shared with the Backup page), `ProfileDetails` (everything),
   `ProfileBrowser` (search, list, details) and `ProfileChooser` (the dialog's content). The search box takes
   the focus; Up and Down move the selection from it; Enter and a double-click choose; Escape cancels.
5. `Services/IProfileDialogs.cs` and `ProfileDialogs.cs`, on `HostProfileDialog`, registered under both types
   as `RunDialog` is, handed its host by `App`.
6. `MainWindow`: the host, first of the three, sized to 80 % of the window as it is resized.
7. Backup page: the drop-down becomes a card with the chosen profile's name and a `Choose…` button.
   `ProfileNames` goes from its view model; `ChooseProfileCommand` and `Summary` arrive.
8. Tests: summary, list, chooser, page, DI (one instance under both types), the fake `IProfileDialogs`.
9. README, QA checklist and `CLAUDE.md` (the third host, the seam).

### Acceptance criteria

- `Choose…` opens a dialog of 80 % of the window, with a search box, every profile and the selected one's
  summary. Choosing shows its name and summary on the page; cancelling changes nothing.
- It can be used from the keyboard alone.
- With no profile, the page says so and the button is greyed out. A search with no match says so.
- 200 profiles open and filter without a visible delay.
- Zero warnings, whole suite green, seen in the real app in both themes and at the minimum window size.

## PHASE02 — Profiles page: list and form dialog

**Status:** TODO

### Steps

1. `ViewModels/ProfileFormViewModel.cs` (`DialogViewModel`): the name and its validation (moved from
   `ProfileNameDialogViewModel`), a `ProfileEditorViewModel`, `IsDirty`, `SaveCommand`, `CancelCommand`, and
   whether it is finished. It stays open when a save is refused; cancelling asks when there are edits.
2. `IProfileDialogs.EditAsync(form)`: the form on `HostProfileDialog`. Any close of a form that is not finished
   is undone in the same call; one that was not Save then counts as Cancel.
3. `Views/ProfileForm.axaml`: the name, then the Input and Output sections.
4. `ProfileCatalog.UpdateAsync(name, profile)`: contents first, then the name, then one reload. `Names`
   becomes a plain ordered list, and its in-place update goes.
5. `ProfilesPageViewModel`: the list, and `New…`, `Edit…`, `Duplicate…`, `Delete…`, `Import…`, `Export…`. The
   selection follows what was saved, duplicated or imported; after a delete the neighbour is selected.
6. `ProfilesPage.axaml`: header, actions, then `ProfileBrowser` filling the page. Enter and a double-click edit.
7. Drops go to the open form.
8. Remove the name prompt: `ProfileNameDialog`, its view model, `ProfileNameRequest`,
   `IDialogService.RequestProfileNameAsync` and their tests.
9. Tests, including the end-to-end ones, which create their profile through the form.
10. README, QA checklist and `CLAUDE.md`.

### Acceptance criteria

- The Profiles page shows the same list as the chooser, filling the page. No drop-down of profiles is left.
- New, Edit and Duplicate open the form. An invalid or taken name says why and greys Save out.
- A refused save says why and keeps the form as it was typed. Escape on an edited form asks first, and
  answering no returns to the form with everything still in it.
- *Add pattern…* works from the form, above it.
- A renamed profile keeps its contents and leaves no file under the old name.
- Zero warnings, whole suite green, seen in the real app.

---

## Out of scope

- Sorting or grouping profiles, and remembering the last one used.
- Following a renamed profile on the Backup page: it lets go of it, as today.
- Any change to the profile files.
