# CODE-REVIEW-3AD8 — [Medium] Host content root and dispose

**Status:** DONE
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-3ad8-host-content-root`, cut from the run-branch tip.
**Run:** review/2026-12-26-solution-review-fixes

## Objective

The app does not read configuration from the folder it is started in, and its host is disposed on exit.

## Finding

`STYLE-01`, severity **Medium**, in [the review of 2026-12-26](../review/2026-12-26-solution.md), which
gives the full reasoning and the recommended fix. Locations at `be2c381`:

- `src/Enigma.Backup.Desktop/App.axaml.cs:54`
- `src/Enigma.Backup.Desktop/App.axaml.cs:100-106`

## Context & constraints

- `Host.CreateApplicationBuilder()` takes the working directory as content root and watches it for
  `appsettings.json`.
- On exit the host is stopped but not disposed, so providers are not flushed.

## Steps

1. Build with `HostApplicationBuilderSettings { ContentRootPath = AppContext.BaseDirectory }`.
2. Dispose the host after `StopAsync` in the `Exit` handler.
3. Check the real app: an `appsettings.json` in the working directory is not read, and the app exits
   cleanly.

## Acceptance criteria

- The content root is the app's own folder.
- Closing the window disposes the host.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- `AvaloniaHostLifetime`, which is unchanged.
- Release notes and the version: 1.6.0 is tagged, so both belong to the next release item.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| One item per finding, or one item with 36 phases | An item per finding | The request asks for a roadmap item per issue | The house default for a review, one item with a phase per finding |
| Configuration beside the executable | Still read | It is the house bootstrap | Disabling configuration files |
