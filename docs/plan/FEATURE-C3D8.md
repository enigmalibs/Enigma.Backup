# FEATURE-C3D8 — Enigma shell window

**Status:** IN PROGRESS
**Type:** FEATURE (multi-phase — 5 phases)
**Run:** feature/2027-01-02-enigma-shell-window

## Objective

The app's window is the `ShellWindow` of Enigma.Avalonia.Desktop 1.6.0. Its title bar holds the app's icon and the
title on the left, and a theme switch, an About button and a Settings button on the right. Its navigation bar is on the
left, with small icons and tooltips. A *Shell* section on the Settings page customizes all of that, and it is saved.

## Context & constraints

- `MainWindow` is a plain `Window` that lays out its rail, its pages and three `ContentDialog` hosts itself.
- **The order of the hosts is load-bearing** (`CLAUDE.md`): profile, run, question. A question raised during a run has to
  draw above the run dialog. The shell owns one dialog host, `DialogHost`, and it draws over its content.
- The shell disables the title bar's items while `DialogHost` is open. It knows nothing of the two other hosts.
- `AddNavigationBar` with a `Service` makes the service's page the window's content. The pages here are built once and
  hidden, so that a half-edited one keeps its state.
- View models never name Avalonia. `Dock`, `NavigationDisplayMode` and `CornerRadius` are Avalonia or library types.
- `SettingsPageViewModel` is the only thing that writes `settings.json`, and losing a preference is never fatal.
- The window's own theme for `NavigationItem` and its `PaneSize` would defeat the display modes of 1.6.0.
- The library draws the window's corners on X11 only. On Windows and macOS they are the system's, and the library's
  window has not been run on those two yet. On X11 the shadow takes 40 px around the window.
- The app has no menu bar, no status bar and no right panel.

## Decisions

| Decision | Rationale |
|---|---|
| The library's shell, and none of its right panel | Asked for |
| No menu bar and no status bar | Asked for only where the app has one |
| The rail on the left, `SmallIconWithTooltip` | Asked for |
| The pages stay hidden or shown in the window's content | See the constraints |
| `StartupErrorWindow` stays a plain window | It is what shows when the start fails: it must depend on as little as possible |

## PHASE01 — Enigma.Avalonia.Desktop 1.6.0

**Status:** DONE

### Steps

1. `Directory.Packages.props`: 1.4.0 → 1.6.0.
2. Repair what the new version breaks or makes wrong. The window's own rail theme goes, for the library's
   `SmallIconWithTooltip`: 1.6.0 marks the selected entry in the item's template, which that theme replaces.

### Acceptance criteria

- No warning and no failing test that the baseline does not have.
- The rail marks the selected page. Each entry has its tooltip and its accessible name.

## PHASE02 — The window on the shell

**Status:** TODO

### Steps

1. `MainWindow` derives from `ShellWindow`, with the app's icon and the title in its title bar.
2. The rail goes in with `AddNavigationBar`; the pages are the window's content.
3. Questions are asked on the shell's `DialogHost`, which takes over the sizes of `HostDialog`.
4. `HostProfileDialog` and `HostRunDialog`, in that order, go in the shell's layer just under `DialogHost`.
5. The title bar's own items are disabled while one of those two is open, as the shell does for its own.
6. `LargeDialogSize` is given the room under the title bar.

### Acceptance criteria

- The title bar shows the icon and the title; there is no menu bar, status bar or right panel.
- A question raised while a run or a profile form is open is drawn above it and can be answered.
- An open dialog covers the rail.
- Dropping files, the first read of the profiles, the theme at the start, and closing the window work as before.

## PHASE03 — Title bar buttons

**Status:** TODO

### Steps

1. `IThemeSwitcher` says whether the dark variant is on screen, and when that changes.
2. `MainWindowViewModel`: a command for the other theme, which goes through the Settings page's view model, and one
   that shows the Settings page. About is the Settings page's own command.
3. Three `ShellTitleBarButton`s: theme, About, Settings.

### Acceptance criteria

- The theme button switches to the variant that is not on screen, from *System* too. The Settings page shows the new
  choice, and it is saved once.
- Its icon and its tooltip follow every change, the system's included.
- About opens the About dialog, and Settings shows the Settings page with its rail entry selected.
- Each button has a tooltip and an accessible name.

## PHASE04 — Shell settings

**Status:** TODO

### Steps

1. `Settings/ShellSettings.cs`, a `shell` block in `settings.json`: the navigation bar's side and display, the icon, the
   title, the three buttons and the corner radius, with their defaults. The app has enums of its own for them.
2. `AppSettingsStore` repairs what can be: a missing block, a radius out of range, a value that is no member.
3. `ViewModels/ShellSettingsViewModel.cs`: the settings as observable properties, written on each change through the
   one writer.
4. The window follows them. `Views/ShellLook.cs` turns them into the shell's own types.

### Acceptance criteria

- Each setting changes the window at once, is written, and is there at the next start.
- A 1.9.0 file reads with the defaults of the new keys and keeps its theme and its check. `formatVersion` stays 1.
- A radius out of range, or one that is no number, is neither applied nor written.
- The dialogs and the rail work with the rail on each of the four sides.

## PHASE05 — Shell section on the Settings page

**Status:** TODO

### Steps

1. A *Shell* section after *Appearance*: the navigation bar's side, its entries, the title bar's five switches, and the
   rounded corners, a library editor.
2. README, *Using it*; the QA checklist.

### Acceptance criteria

- Each control shows its setting and changes it.
- The corner radius is offered on Linux only, where it has an effect.
- The page reads well at the window's minimum size, in both themes.

## Beyond the draft

| Dimension | Resolution |
|---|---|
| Security & authorization | Not applicable: no credential or access path changes |
| Input validation | The corner radius has a range, in the field and in the file |
| Performance | Not applicable: a handful of bindings |
| Concurrency | Everything is on the UI thread; a run asks its questions as before |
| Error handling | A preference that cannot be read or written never stops the app |
| UX edge cases | An open dialog, a maximized window, the minimum size, the rail on each side |
| Accessibility & i18n | A tooltip and an accessible name for each button and control; the rail keeps the keyboard's way to the settings; English only, as the app is |
| Observability | Not applicable: nothing new can fail |
| Data migration | None: new keys with defaults. 1.9.0 ignores them |
| Deployment | Not applicable: same packages, same scripts |
| Licensing | The library is the house's own, MIT |
| Testing | View model, store and mapping tests. The window itself is driven on Avalonia's headless platform and for real, outside the suite |
| Documentation | README, QA checklist, `CLAUDE.md`, release notes |

## Out of scope

- The shell's right panel, menu bar and status bar.
- Rounded corners where the system draws the frame.
- Remembering the size of the window.
- Running the window on Windows and macOS.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Where the run and the profile dialogs are drawn | In the shell's template, just under its dialog host | They cover the rail and stay under the questions, as Enigma.GitClient does | In the window's content: the rail would be live beside an open dialog. A second window |
| What "all that" covers in the settings | The bar's side and display, icon, title, three buttons, corner radius | Everything the request names that this app has | Switches for a menu or a status bar: there is nothing to show |
| The theme button under *System* | The opposite of what is on screen, as a fixed theme | It always does what it shows; *System* stays in the settings | Three states in turn: one of them would change nothing on screen |
| The theme button's icon | A sun in the dark theme, a moon in the light one | It shows what a click gives, as in the other Enigma apps | One fixed icon |
| The theme, About and Settings cards on the page | Kept | Two ways were asked for, and the buttons can be hidden | Moving them to the title bar |
| The corner radius | 8 by default, 0 to 16 | The library's default, that of its cards and dialogs | 4, barely seen; more than 16, which cuts into the icon |
| The corner radius on Windows and macOS | Not offered | A setting without effect is noise | Shown with a note |
| The settings file's version | Unchanged, 1 | Older versions would otherwise drop the theme too | 2 |
