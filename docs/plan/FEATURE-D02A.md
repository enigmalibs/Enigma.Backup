# FEATURE-D02A — Every NuGet package at its latest

**Status:** IN PROGRESS
**Type:** FEATURE (multi-phase — 3 phases)
**Branch (per phase, at build time):** `feature/feature-d02a-phaseNN-<slug>`, one branch per phase, cut from the run-branch tip.
**Run:** feature/2026-12-31-packages-profile-list

## Objective

Every package pinned in `Directory.Packages.props` is on its latest stable version, Enigma.Avalonia.Desktop
first. The app behaves as before, and archives written by earlier releases still open.

## Context & constraints

`dotnet list Enigma.Backup.slnx package --outdated` on 2026-12-31 (nuget.org):

| Package | Pinned | Latest | Phase |
|---|---|---|---|
| Enigma.Avalonia.Desktop | 1.3.0 | 1.4.0 (net10.0 only; Avalonia ≥ 12.1.4; no longer brings Enigma.Core) | 01 |
| Avalonia, .Desktop, .Themes.Fluent, .Fonts.Inter | 12.1.4 | 12.2.2 | 01 |
| Enigma.Icons, .Phosphor, .Avalonia | 1.0.0 | 1.1.1 (same API and artwork) | 01 |
| Enigma.Core | 2.0.0 | 3.0.1 (major) | 02 |
| Microsoft.Extensions.Hosting, .DependencyInjection(.Abstractions), .FileSystemGlobbing | 10.0.16 | 11.0.1 (major, has a net10.0 build) | 02 |
| ZstdSharp.Port | 0.8.8 | 0.9.1 (ports zstd 1.6.0) | 03 |

Already at their latest: AvaloniaUI.DiagnosticsSupport 2.2.3, CommunityToolkit.Mvvm 8.4.2, xunit.v3 4.0.4.

- **The Avalonia set moves as a unit.** Enigma.Avalonia.Desktop 1.4.0 has 12.1.4 as its minimum, and its
  own test suite passes on 12.2.2 (its release notes say so).
- **What 1.4.0 changes for this app** (its *Breaking Changes*):
  - `ContentDialog` focuses its main button when it opens (`FocusMainButton`). On the run dialog that button
    is **Cancel**: an Enter or a Space would stop a backup. Content that takes the focus itself keeps it.
  - `Closed` is raised exactly once per closing. `RunDialog` reopens the dialog from inside that event.
  - The dialog's buttons follow their command's `CanExecute`, which `DialogService` and `RunDialog` work
    around today, and `CLAUDE.md` says they do not.
  - `ContentDialogService` shows its dialogs one after the other. `DialogTurns` already does, and also
    drops the question of a run that was stopped, so it stays.
- **Enigma.Core 3.x** changes the factory interfaces (one `Create` member, the named methods became
  extension methods) and must be recompiled against. `GoldenArchiveCompatibilityTests` is the gate for the
  primitives. The fixture is never regenerated.
- **ZstdSharp.Port 0.9.1 was held back by 1.7.0** because it is the code that writes and reads every default
  backup, and "deserves an item with old-and-new round trips of its own". That is PHASE03.

---

## PHASE01 — Avalonia 12.2.2 & Enigma libraries

**Status:** DONE

### Steps

1. `Directory.Packages.props`: the Avalonia set to 12.2.2, Enigma.Avalonia.Desktop to 1.4.0, the three
   Enigma.Icons packages to 1.1.1. Correct the comments that name versions or the transitive Enigma.Core.
2. Fix what the build reports, at its cause.
3. `HostRunDialog`: `FocusMainButton="False"`, so opening or reopening it never puts the focus on Cancel.
   When `RunDialog` reopens the host, give the focus back to its content, or Enter and Escape stop reaching
   the dialog once the run is over.
4. `DialogService`: remove the workaround for buttons that ignored `CanExecute` (the command wrapper and
   `isPrimaryEnabled`), now that the library follows the command. Every dialog keeps its behaviour.
5. Drive the real app: a run with Escape and a scrim click during it, a question above a run, the name
   prompt with an invalid name, About, the Settings page's theme switch.
6. `CLAUDE.md`: the coupled-set version, the transitive Enigma.Core sentence, the `CanExecute` sentence.

### Acceptance criteria

- `--outdated` lists only the packages of phases 02 and 03.
- Debug and Release builds have zero warnings, XAML ones included. The whole suite is green.
- In the real app: a run dialog never gives Cancel the focus; Escape during a run changes nothing; Enter
  and Escape close the outcome; an invalid name keeps OK greyed out.

## PHASE02 — Enigma.Core 3, MS Extensions 11

**Status:** DONE

### Steps

1. `Directory.Packages.props`: Enigma.Core 3.0.1, Microsoft.Extensions.* 11.0.1. Correct the comments.
2. Fix what the build reports. Expected: nothing, since only named factory methods are called.
3. Run the whole suite, with `GoldenArchiveCompatibilityTests` as the gate. Start the real app.
4. `CLAUDE.md`: the sentence on where Enigma.Core comes from.

### Acceptance criteria

- The golden 1.0.0 archive verifies and restores, fixture untouched.
- Zero warnings, whole suite green, and the app starts and stops with a `SIGTERM`
  (`AvaloniaHostLifetime` still replaces the host's own lifetime).

## PHASE03 — ZstdSharp.Port 0.9.1

**Status:** TODO

### Steps

1. **Before the bump**, write an unencrypted `.tar.zst` with the real 1.7.0 code (ZstdSharp.Port 0.8.8), over
   a tree large and varied enough to use more than one zstd block and all three block types (compressed, raw,
   run-length). Keep it in `Fixtures/` beside the 1.0.0 one, with its sidecar, its tree listing and its recipe
   in `Fixtures/README.md`.
2. Tests: this build verifies and restores that archive byte for byte.
3. `Directory.Packages.props`: ZstdSharp.Port 0.9.1.
4. **The other direction**, by hand, because a test cannot hold an older build: the 1.7.0 code restores an
   archive written by the new build, and the system's `zstd` and `tar` read it. Record both in the done doc.
5. Compare the size and the duration of a large backup before and after.
6. `CLAUDE.md`: the fixtures sentence names both archives.

### Acceptance criteria

- `--outdated` reports nothing. `--vulnerable --include-transitive` reports nothing.
- An archive written by 0.8.8 restores under 0.9.1, in the suite; one written by 0.9.1 restores under 1.7.0,
  checked by hand.
- A truncated or corrupted `.tar.zst` is still reported as damaged (existing tests).
- No meaningful loss of speed or size; a measured one is recorded.

---

## Out of scope

- Adopting new library features the app does not need (`AccentPalette`).
- The SDK pin in `global.json`; moving to .NET 11.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Majors | All taken | The draft says "latest version" for every package | Patches only |
| Microsoft.Extensions 11 on a .NET 10 app, held back until now | Taken | It ships a `net10.0` build, and the draft overrides the earlier caution. GitClient runs it on `net10.0` | 10.0.16 |
| ZstdSharp.Port 0.9.1 | Taken, in a phase of its own with an archive from the previous release | 1.7.0 asked for exactly that before moving it | Moving it with the others; holding it back again |
| A package that turns out not to work | Held at its newest working version and recorded | An update should not become a rewrite | Quarantining the item |
| The `CanExecute` workaround | Removed | Its reason is gone, and its comments would now be false | Keeping it with new comments |
| `DialogTurns` | Kept | It also drops the question of a stopped run, which the library's queue does not | Removing it |
| Order in the run | First | Everything after it is built and tested on what ships | Last |
