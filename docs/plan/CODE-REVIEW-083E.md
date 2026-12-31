# CODE-REVIEW-083E — [Medium] Split ProfileEditorViewModel

**Status:** TODO
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-083e-split-profile-editor`, cut from the run-branch tip.
**Run:** review/2026-12-31-solution-review-fixes

## Objective

The profile editor is composed of the parts its views already have.

## Finding

`SOLID-02`, severity **Medium**, in [the review of 2026-12-31](../review/2026-12-31-solution.md), which gives the
full reasoning and the recommended fix. Locations at `64a19f5`:

- `src/Enigma.Backup.Desktop/ViewModels/ProfileEditorViewModel.cs:31`

## Context & constraints

- Compiled bindings: every view keeps an `x:DataType`.
- The container hands out `Func<ProfileEditorViewModel>`; the parts belong to one editor and are never shared.

## Steps

1. `InputsEditorViewModel` for the input list and its commands; `ExcludesEditorViewModel` for the exclude patterns and their toggle.
2. `ProfileEditorViewModel` keeps the options, the output folder, the dirty state and the mapping, and exposes the two.
3. `Views/InputsEditor` and the excludes markup bind to their own view model; the tests split the same way.

## Acceptance criteria

- No class of the three is over about 300 lines.
- The form, checked in the running app, works as before.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- New behaviour.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| How a part reports a change | An event the editor turns into its dirty state | The parts need to know nothing of the editor | Passing the editor in |
