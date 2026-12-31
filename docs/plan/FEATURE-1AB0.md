# FEATURE-1AB0 — Exclude patterns behind a toggle

**Status:** TODO
**Type:** FEATURE
**Branch:** `feature/feature-1ab0-exclude-toggle`
**Run:** feature/2026-12-31-packages-profile-list

## Objective

Exclude patterns are rarely used, but their title, field and list take a third of the Input section. They are
hidden by default behind a toggle that shows them.

## Context & constraints

- `Views/InputsEditor.axaml` is the one editor of inputs, on the Backup page (a one-off) and for a profile.
  Its view model is `ProfileEditorViewModel`.
- The patterns are part of a profile (`BackupProfile.ExcludeGlobs`). Whether they are *shown* is not: it is
  state of the window, never saved, and it must not mark a profile as edited.
- **A hidden pattern still leaves files out of the backup.** The section must never hide that silently.

## Steps

1. `ProfileEditorViewModel`:
   - `ShowExcludes` (`bool`, default `false`); changing it does not touch `IsDirty` nor raise `Changed`.
   - `LoadFrom` sets it to whether the profile has any exclude pattern, so `Reset` hides the section.
   - `ExcludesDescription`: what the patterns are for when there is none, otherwise how many apply
     ("2 patterns leave files out of every backup."), kept up to date as patterns come and go.
2. `InputsEditor.axaml`: a `SettingsCard` "Exclude patterns", as the encryption card of `OutputEditor`: icon
   `Funnel`, the description above, and a `ToggleSwitch` reading `Shown` / `Hidden`. The field, its Remove
   button and the list are visible only while it is on.
3. Tests in `ProfileEditorViewModelTests`.
4. README (*Using it*, step 2) and QA checklist (3.4).

## Acceptance criteria

- A new or one-off backup shows no exclude field until the toggle is switched on.
- Loading a profile that has patterns shows them; loading one that has none hides the section.
- Hiding the section keeps the patterns, and the card says how many still apply.
- Switching the toggle never marks a profile as having unsaved changes.
- Zero warnings, whole suite green, seen in the real app.

## Out of scope

- Remembering the toggle between two starts. Changing what an exclude pattern does.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| What the toggle does | Shows and hides, nothing else | What the draft asks | Clearing the patterns when switched off (loses work); suspending them (a new feature, and a second state to save) |
| Patterns that exist while hidden | The card counts them, and a profile that has some opens with them shown | A rule nobody sees that leaves files out is how a backup turns out incomplete | Hiding them without a word |
| The switch's texts | `Shown` / `Hidden` | `On` / `Off` would read as switching the patterns off | `On` / `Off` |
| Remembered between starts | No | The state follows from the profile; a preference would only hide patterns that exist | A setting in `settings.json` |
| Its look | A `SettingsCard`, like *Encrypt with a password* | Same kind of choice, same look | A bare switch beside the title |
