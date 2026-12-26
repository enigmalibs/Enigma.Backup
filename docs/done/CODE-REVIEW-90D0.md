# CODE-REVIEW-90D0 — [Medium] Virtualise the outcome lists

**Branch:** `review/code-review-90d0-virtualise-outcome`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

The outcome of a run built a text block for every entry it left out and every warning, thousands of them
after "Skip, for every further error" on a tree the user cannot read, and the window froze while it did.
Both lists now virtualise in a scrolling height of their own.

## Files/modules touched

- Created:
  - `docs/done/CODE-REVIEW-90D0.md`
- Modified:
  - `docs/plan/CODE-REVIEW-90D0.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Desktop/Views/RunView.axaml`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| A virtualising `ItemsControl` in a `ScrollViewer`, not a `ListBox` | The `ItemsControl` | The finding asks for a list without selection chrome, and this one has none to remove. The lines stay selectable text |
| The lists' scroll bars | Always shown when a list does not fit | A list cut at a whole line looks complete otherwise |

## Deviations & follow-ups

- None. Every entry is still there: nothing is capped.

## Build/test evidence

- Baseline: the run's, in [CODE-REVIEW-B8A6](CODE-REVIEW-B8A6.md): 591 passed, 0 failed, 0 skipped; 0 warnings.
- After the change: Debug and Release builds with **0 warnings, 0 errors**; the whole suite **653 total, 653 passed, 0 failed, 0 skipped** (Core 299, Desktop 354; both test projects, run side by side).
- Real app, headless, an outcome with 3,000 entries in each list: 6,000 text blocks and a UI gap of 1.7
  to 3.7 s before, 6 text blocks and about 50 ms after. Looked at in both themes, at the top and at the
  end of the lists, and with 3 entries in each.
- No test added: it is markup, which the headless view-model tests do not load.
- Fix budget: 0 cycles used.

## Documentation sweep

- Nothing to change.
