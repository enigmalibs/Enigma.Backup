# CODE-REVIEW-1C5A — [Low] One caption text style

**Status:** DONE
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-1c5a-caption-style`, cut from the run-branch tip.
**Run:** review/2026-12-31-solution-review-fixes

## Objective

The small caption is one class, not seven literals.

## Finding

`XAML-01`, severity **Low**, in [the review of 2026-12-31](../review/2026-12-31-solution.md), which gives the
full reasoning and the recommended fix. Locations at `64a19f5`:

- `src/Enigma.Backup.Desktop/Views/ErrorDecisionDialog.axaml:26`
- `src/Enigma.Backup.Desktop/Views/InputsEditor.axaml:69`
- `src/Enigma.Backup.Desktop/Views/PatternInputDialog.axaml:49`
- `src/Enigma.Backup.Desktop/Views/ProfileBrowser.axaml:43, 64`
- `src/Enigma.Backup.Desktop/Views/RunView.axaml:80`
- `src/Enigma.Backup.Desktop/Views/UnhandledErrorDialog.axaml:57`

## Context & constraints

- `Styles/Shared.axaml` holds the looks more than one view uses.

## Steps

1. Add `caption` to `Styles/Shared.axaml`, use it in the seven places, and name it in `CLAUDE.md`'s list.

## Acceptance criteria

- No `FontSize="12"` is left in the views, and the app looks the same.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- Other font sizes.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Combine with `muted` | No, two classes | Not every caption is muted | A `caption` that also sets the colour |
