# FEATURE-5C9D — Password prompt on Enigma editors

**Status:** DONE
**Type:** FEATURE (single-phase)
**Run:** feature/2027-01-02-enigma-shell-window

## Objective

Every field the user types in is an editor of Enigma.Avalonia.Desktop.

## Context & constraints

- Seven fields are editors already: the output folder, the pattern dialog's two, the excludes, the profile's name and the
  search. Two plain `TextBox`es are left that take input, both in the password prompt.
- `UnhandledErrorDialog` has a read-only `TextBox` for the details of an error. The dialog is the same in every Enigma
  app: "change it there and here together, or not at all".
- A password lives in its view model only while the dialog is open, and the fields are bound so that clearing one
  clears the other.

## Steps

1. `PasswordDialog`: two `TextEditor`s with a title, still masked.
2. *The two passwords do not match* is said by the second field, as its own error.
3. The focus still goes to the first field.

## Acceptance criteria

- The characters are masked in both fields, and the second field shows only when a new archive is made.
- A mismatch marks the second field and says why; it goes as soon as they match.
- Enter accepts once the password is valid, and not before. Both fields are empty after the dialog has closed.

## Out of scope

- A button that shows the password.
- The details of an unexpected error.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| The details box of the error dialog | Stays a `TextBox` | Nothing is typed there, and Enigma.GitClient kept it in its own move to the editors | `MultiLineTextEditor` here alone |
| Where the mismatch is said | In the second field | It is what the editors have an error state for | The text under both fields, as before |
