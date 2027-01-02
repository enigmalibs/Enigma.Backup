# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

Enigma.Backup is a cross-platform Avalonia 12 / .NET 10 desktop app that packs selected files and
folders into a single compressed — optionally AES-256-GCM encrypted — archive, and restores and
verifies it again. The work is planned phase by phase: read `docs/plan/FEATURE-3E11.md` first (the
canonical plan: validated decisions, architecture, the `EBK1` container spec, per-phase steps and
acceptance criteria) and `docs/roadmap.md` (status of every item/phase). `README.md` covers what the
app is and how to build it. This file captures only what those don't, or what is easy to get wrong.

## Commands

```bash
dotnet build Enigma.Backup.slnx                 # build all (solution is .slnx, not .sln)
dotnet build Enigma.Backup.slnx -c Release      # also check Release: DiagnosticsSupport/#if DEBUG paths
dotnet run --project src/Enigma.Backup.Desktop  # run the desktop app
dotnet test --solution Enigma.Backup.slnx       # xUnit v3 on MTP — note: --solution, not a positional arg
./publish.sh                                    # release zips for win-x64 + linux-x64 (publish.ps1 on Windows)
./packaging/linux/publish.sh                    # plain ReadyToRun publish into bin/ (windows/publish.ps1|.bat)
./packaging/linux/install.sh                    # per-user Linux install; uninstall.sh removes it
.\packaging\windows\buildmsi.ps1                # Windows MSI into artifacts/ (buildmsi.bat) — runs git clean -dxf!
```

`publish.sh` / `publish.ps1` build self-contained single-file apps into `artifacts/publish/<rid>/`
and zip them; `<Version>` in `Directory.Build.props` names the zips. Build the **linux-x64** zip from
Linux — `Compress-Archive` records no Unix file mode. Full procedure: `docs/RELEASE.md`. The
`packaging/` scripts are the plain publish and the Linux installer every Enigma app has, not the release:
keep `packaging/linux/*.sh` at mode `100755` (`git update-index --chmod=+x` when adding one from Windows)
and `publish.bat` / `buildmsi.bat` CRLF (`.gitattributes` does the latter).

`buildmsi.ps1` cleans the repository with `git clean -dxf` **before** it publishes, so never run it in a
tree with work you have not committed — verify it in a scratch clone instead. It packages
`packaging/windows/publish.ps1`'s output with the vendored Enigma.Msi worker
(`packaging/windows/Enigma.Msi.Worker/`, refreshed only as its README says; WixSharp's `.wixsharp/`
beside it is ignored) and writes the Enigma.Msi profile itself, so a release edits nothing for it. Its
`$UpgradeCode` is the product line's identity in Windows Installer and **never changes** — a new one
installs beside the old version instead of upgrading it; `WindowsInstallerTests` pins it. The script is
ASCII on purpose: Windows PowerShell 5.1 reads a BOM-less script as ANSI.

**Warnings are build errors solution-wide** (`TreatWarningsAsErrors`), and the root `.editorconfig`
is enforced at build time (`EnforceCodeStyleInBuild`) — a style rule at `warning` severity fails the
build. Both live in `Directory.Build.props` / `.editorconfig` at the root; don't repeat those
properties in a `.csproj`.

## Architecture

Two production projects (`src/`), both `net10.0` on purpose:

- **`Enigma.Backup.Core`** — everything: profiles + JSON persistence, input scanning with glob
  excludes and pattern inputs, the streaming `scan → tar → compress → [encrypt] → file` pipeline (or
  `scan → zip → file`), restore, and verification. Targets `net10.0` rather than `netstandard2.0`
  because it is built on `System.Formats.Tar` (see the csproj comment).
- **`Enigma.Backup.Desktop`** — Avalonia 12 MVVM app, bootstrapped through
  `Microsoft.Extensions.Hosting` (`App.OnFrameworkInitializationCompleted` builds and starts the
  `IHost`, resolves `MainWindow` from DI, and stops the host on exit). The only project that touches
  Avalonia. Its look comes from the house control library **`Enigma.Avalonia.Desktop`**: `App.axaml`
  keeps `<FluentTheme />` in `Application.Styles` (the library themes only its own controls, plus
  `TextBox`/`ComboBox` via FluentTheme's key overrides — drop it and everything else goes
  untemplated) and merges `avares://Enigma.Avalonia.Desktop/Themes/Fluent.axaml` into
  `Application.Resources` as a **`ResourceInclude`**; a `StyleInclude` fails the build with
  `AVLN2000`. Anything of ours merged there goes **after** it — a control theme of ours would read the
  library's brushes, and on a duplicate key the last dictionary wins, so anything of ours merged
  *before* it is silently ignored. Colours are the library's `Enigma*` brush keys, **always `DynamicResource`** —
  `StaticResource` freezes the colour and the control stops following a theme switch. `MainWindow` is the
  library's **`ShellWindow`**, whose theme paints the window and draws the title bar; a plain `Window`, such as
  `StartupErrorWindow`, has to set its own `Background` (`EnigmaBackgroundBrush`). The shell's menu bar, status bar
  and right panel are left unset.
  A look that more than one view uses (`muted`, `caption`, `section`, `validation`, `glyphrow`, `glyph`,
  `inline`, `mono`) is a class in `Styles/Shared.axaml`, included in `Application.Styles` after
  `<FluentTheme />` so every window has it; `MainWindow`'s own `ShellWindow.Styles` holds only what that
  window alone uses.
  Icons come from `Enigma.Icons.Phosphor` through `xmlns:ei="https://github.com/josueclement/Enigma.Icons"`.

Invariants that are easy to violate and must be preserved:

- **The core has zero UI dependencies and stays CLI-ready.** Every interactive decision enters
  through an interface — `IBackupErrorHandler` (Skip/Retry/Abort + apply-to-all), the restore
  conflict handler, progress via `IProgress<T>`. Never reference Avalonia, show a dialog, or read the
  console from Core; the Desktop implements those interfaces with dialogs, tests implement them
  programmatically.
- **The Desktop's view models never name Avalonia either.** File pickers, dialogs, the run dialog, the
  profile dialogs, the theme variant, opening a folder on the desktop, and UI-thread marshaling enter through
  `IFilePicker` / `IDialogService` / `IRunDialog` / `IProfileDialogs` / `IThemeSwitcher` / `IShellLauncher` /
  `IUiDispatcher`
  (`Desktop/Services/`, with the Avalonia
  implementations beside them); only the Views, `App` and those implementations touch Avalonia types.
  That includes the rail: its `NavigationItem`s are controls, so `MainWindow`'s code-behind builds them
  and syncs the selection with `MainWindowViewModel.CurrentPage` (an `AppPage`); the pages are shown and
  hidden, never rebuilt, so each keeps its state. That is why `AddNavigationBar` is given no `Service`: the shell
  would make the service's page the window's whole content.
  `IShellLauncher`, `IRunDialog` and `IProfileDialogs` are the three whose implementations are *also*
  registered under their concrete types, because `App` has to hand `ShellLauncher` the window's `TopLevel`
  and `RunDialog` and `ProfileDialogs` their `ContentDialog` hosts, and the interfaces deliberately name no
  Avalonia type — each pair resolves to one instance, and tests pin that they do.
  This is what keeps `Enigma.Backup.Desktop.Tests` headless — including the end-to-end test that drives
  the real pipeline through the real container, which therefore has to register fakes for the seams
  whose real implementations reach for a host control.
- **The control library's own services are consumed only inside `Desktop/Services/`, behind those
  interfaces — no view model ever injects one.** `IContentDialogService` hands the caller an Avalonia
  control and the picker services deal in `IStorageFile`, so injecting one anywhere else breaks the
  invariant above. They are registered by `AddEnigmaAvaloniaDesktop()` (the package ships no such
  extension) and the ones the app uses are handed their host control — or the window's storage
  provider — once in `App.OnFrameworkInitializationCompleted`, before the window is shown; skip that and
  the first call throws. The overlay, info-bar and navigation services are registered with the set and
  never called: the shell has hosts for them, and nothing hands those over. Since dialogs and pickers no longer
  need an owner `Window`, nothing supplies one: don't reintroduce a service that holds the main window.
- **The dialog hosts are stacked `HostProfileDialog` → `HostRunDialog` → the shell's `DialogHost`, in that
  order.** All are `ContentDialog`s, and a `Panel` z-stacks its children: a mid-run decision
  (unreadable file, restore conflict, password) is raised *while* the run dialog is open — behind it, the
  question cannot be clicked and the app looks hung. The first two are in `Views/WindowDialogs`, which
  `MainWindow.OnApplyTemplate` puts in the shell's template just before `PART_DialogHost`: in the window's content
  they would leave the rail live beside an open dialog. A library update that renames that part fails the start.
  `HostProfileDialog` is for the dialogs that show profiles — the chooser and the form a profile is edited in,
  whose questions are raised above it too:
  `LargeDialogSize` sizes it to the room under the title bar, and its `fill` class stops the library from
  scrolling the content, so that a list in it scrolls by itself under a fixed search box.
- **A run lives in a dialog of its own, and it must always end closable.** `IRunDialog` (implemented
  by `Services/RunDialog` on `HostRunDialog`, its content `Views/RunView`) shows one `RunViewModel` per
  run: progress and Cancel while it runs, then — in the same dialog — the outcome and Close. The
  library's dialog closes itself on any button, Escape or a scrim click, so while `IsRunning` is true
  `RunDialog` reopens it in the same call (`ShownRun` holds that rule, without the control, so it is
  tested); only Cancel stops a run, and the dialog stays up to show it stopping. That makes `RunCoordinator.RunAsync`'s `finally`, which always calls `run.Finish(...)`,
  load-bearing: a run never finished is a dialog nobody can close. The operation itself runs in the
  coordinator's `Task.Run`, because a scan is synchronous and would otherwise hold the UI thread, dialog
  and Cancel button included. Progress reaches the dialog only through `RunViewModel.Report`. Core reports
  twice per file, so `DispatchedProgress` keeps the latest report only and shows it below a click's priority:
  queue every report and the window freezes until they are all shown, Cancel included. The run
  dialog is deliberately *not* on `DialogService`'s gate (its own questions must draw above it), and there
  is no outcome banner and no "Last run" panel — the dialog is the outcome.
- **A profile's form closes only when it is finished.** `ProfileFormViewModel.MayClose` says when: saved,
  discarded, or never changed. Any other close is undone in the same call, as `RunDialog` does, and Cancel,
  Escape and a click outside then ask *Discard the changes?*. A refused save must leave the form as typed.
  `ProfileCatalog.UpdateAsync` writes the contents first and the new name second, so that a failure in
  between leaves one whole profile under the name the form still has.
- **An in-window dialog has to be given the keyboard focus.** `ContentDialog` handles Escape itself and
  each dialog's content binds Enter, but both need the focus to be inside the dialog; a window used to
  grant that for free. Every dialog content takes it on attach (posted at `DispatcherPriority.Loaded`,
  because the content is attached while the host is still collapsed). Without it the keys reach the
  window *behind* the scrim. The library would focus a dialog's main button by itself where the content did
  not; `HostRunDialog` turns that off (`FocusMainButton="False"`), because its button is Cancel and an Enter
  or a Space would stop a backup — so `RunDialog` gives the focus back to the content when it reopens.
  `HostProfileDialog` turns it off as well: reopening a form would pull the focus from under the question
  raised above it. The
  dialog's own buttons follow their command's `CanExecute`: a question that validates input only needs its
  accept command to refuse.
- **The dialogs take turns.** `DialogService` holds a one-slot gate (`DialogTurns`) from the moment a dialog is raised
  until it has closed, because the question host replaces whatever it holds: a dialog asked for while another
  is open waits. So never show a dialog from inside another dialog's handler — it would wait on itself
  forever — and never put content on `IContentDialogService` around `DialogService`, which would bypass
  the gate.
- **Unhandled exceptions end in the safety net, which waits its turn.** `UnhandledExceptionHooks`
  (static: `Install` is `Main`'s first line, `InstallDispatcher` the first line of `App`'s composition)
  hands every exception nothing else caught to `UnhandledErrorReporter`. The reporter logs it at once,
  then shows it through `IDialogService.ShowUnhandledErrorAsync`, behind any open question. It is
  attached on the window's `Opened` — reports before that are buffered — and detached on `Exit` before
  the host stops. `UnhandledErrorPolicy` decides what is shown: one dialog at a time, later errors counted
  into it, the same error again within a minute only logged, requested cancellations never. It is a
  safety net, not error handling: a failure the app expects is still said where it happens. A failure
  inside `App.Compose` — before there is a container or a main window — is caught in
  `OnFrameworkInitializationCompleted`, which disposes the half-built host and makes a
  `StartupErrorWindow` the main window instead: the same dialog on a host of its own, configured by hand
  because `DialogService` may be what failed. Closing it ends the app.
- **The app's own preferences are Desktop-owned, and losing them is never fatal.** The theme variant
  (`System` / `Light` / `Dark`, default `System`), whether `BackupCheck` reads each archive back after it is
  written (default no) and how the window around the pages looks (`ShellSettings`, which `ShellSettingsViewModel`
  changes and `MainWindow` follows) live in `Desktop/Settings/` and are written to
  `<config>/Enigma.Backup/settings.json`, beside the `profiles/` folder — deliberately *not* in Core: a
  theme variant means nothing to a CLI, so a settings concept there would be UI leaking inward past the
  first invariant above. `IAppSettingsStore` is synchronous because the stored variant has to be applied
  before the window is shown, and neither of its calls throws — a missing, unreadable or malformed file
  reads as the defaults with a log line, so a hand-edited preference can never stop the app from
  opening. `System` is a value of its own (`ThemeVariant.Default`), not the absence of one: collapse it
  into "whatever we last saw" and "follow the OS" becomes unreachable after the first click.
- **The log file is the only record of a run that outlives the app.** `Desktop/Logging/`'s
  `RollingFileLoggerProvider` writes `Information` and above to `<config>/Enigma.Backup/logs/` (five files of
  1 MiB at most), opening the file per entry so the last line before a crash is there. It never throws. A
  start that fails is written by `App` itself, because the host's logging may be what failed.
- **Passwords are parameters, never state.** They cross the API as a parameter, are prompted per run,
  and are never persisted, logged, or cached.
- **The pipeline is single-pass and streaming.** Nothing is staged elsewhere, constant memory regardless of
  archive size; the SHA-256 sidecar is computed on the output bytes while writing. The archive is written as
  `<name>.partial` and renamed only once it is flushed to the device, so its real name always means a finished
  one. The one documented
  exception is zip's central directory, which is held until the archive closes — ~100 bytes per
  *entry*, linear in entry count and still independent of archive size. A restore writes each file once
  too, under a temporary name in its own destination folder, and moves it into place when it is complete
  — so a real name never holds half a file, and a failed overwrite never costs the user the old one.
- **`Zip` is a sibling of the container, not a change to it, and it is never encrypted.** It sits in
  `CompressionAlgorithm` because the user's choice is "what kind of file do I get" — one control — but
  a zip is an archive, not a stream codec, so it does **not** go through `CompressionStreams`:
  `BackupService` writes through the internal `IArchiveEntryWriter` seam (`TarEntryWriter` /
  `ZipEntryWriter`), and `ArchiveReader` has a method for each kind, which apply the *same* name check and
  hand their entries to the *same* `IArchiveVisitor`. Two things are load-bearing: `HashingWriteStream.CanSeek` is `false`, which
  is what makes `ZipArchive` write trailing data descriptors instead of seeking back to patch a header
  the digest already covered; and `ZipEntryWriter` writes **local** wall-clock timestamps, because a DOS
  date carries no zone and every tool — including `ZipArchiveEntry.LastWriteTime` on the way back in —
  reads one as local. `Encrypt` + `Zip` is refused by `BackupService` before the output is named, and
  the Desktop clears and disables the toggle (`ProfileEditorViewModel.CanEncrypt`), so `.zip.enc` is
  unreachable rather than merely unwanted. `ArchiveFormatDetector` knows **two** zip signatures:
  `PK\x03\x04`, and `PK\x05\x06` for an entry-less archive, which a run whose every input was skipped
  really does produce.
- **A check of an archive reads it exactly as a restore does.** `ArchiveReader` is the only code that walks an
  archive's entries; `RestoreService` gives it a visitor that writes (`EntryRestorer`), `VerificationService`
  one that reads and forgets (`ContentsCheck`). A second way of reading would make the check prove nothing. A
  tar is read *through* the hashing stream, so its digest and its contents take one read of the disk; a zip is
  read by seeking, so it takes two. `Verdict` alone words the outcome, and what each outcome does not prove.
- **`Blocking` is the one place in Core that blocks on asynchronous code, and no run may reach it.** A `Stream`
  has to offer a synchronous `Read`, `Write` and `Dispose`, and the cipher under the container streams has none,
  so those overloads go through `Blocking`, on another thread, where they cannot deadlock. The pipeline itself
  awaits all the way: `await using`, `CopyToAsync`, asynchronous reads. `BlockingBridgeTests` fails when a run
  takes the other way. `Blocking` goes when `Enigma.Core` gets a synchronous cipher.
- **Composition roots are the two `AddEnigmaBackup*` extensions** (`Core/Hosting/`,
  `Desktop/Hosting/ServiceCollectionExtensions.cs`). Register services there; nothing news up a
  service.
- **`AvaloniaHostLifetime` is load-bearing, not dead code.** It is a no-op `IHostLifetime` that
  `AddEnigmaBackupDesktop` *replaces* the host builder's `ConsoleLifetime` with. Delete it as
  "an empty class" and the app silently goes back to **ignoring `SIGTERM`** — `ConsoleLifetime`
  cancels the signal and then waits for a `StopAsync` that never comes, because Avalonia owns the
  foreground loop and `App` calls `_host.Start()`, not `Run()`. A session logout hangs. Keep the
  `Replace` too: the host builder registers its own lifetime first, so `TryAdd` would do nothing.
- **The `EBK1` container format is specified in the plan, and version 1 is now frozen.** The window
  for refining field details *within* version 1 closed at 1.0.0: archives written by every released
  build are in people's hands, so **any** change to the layout bumps the version byte and is called
  out as breaking in `RELEASENOTES.md`. Every release since has carried the opposite claim — that the
  byte is unchanged and old archives still open — and `GoldenArchiveCompatibilityTests` is what backs
  it. The reader's limits (`Ebk1Options.Max…`) are not layout: they bound what somebody else's header can
  make the app allocate and compute, and may move as long as they keep what every release has written.
- **A profile is written as the lowest format version that can express it.**
  `BackupProfile.CurrentFormatVersion` is 2 and `MinimumFormatVersion` is 1; `ProfileSerializer` reads
  both and writes **2 only when the profile carries something version 1 has no field for, or names a
  value version 1 never knew** — today a `PatternInputs` entry, or `Compression: Zip` — and 1
  otherwise, stamping the profile with what it wrote. That rule *is* the
  compatibility claim in the release notes: a profile using no newer feature is still readable by
  1.0.x/1.1.0, while one that does use a newer feature is refused loudly by those builds instead of
  being read as less than it says. So a new feature extends `RequiredFormatVersion`, never the
  unconditional write; a serializer test pins that a feature-free profile still writes 1. Reading is
  the lenient half — a hand-edited version-1 file carrying a version-2 field is read rather than
  refused, and the next save states 2, which is what the profile actually is.
- **A pattern input is a rule, not a place, and it never merges.** `PatternInput` is a
  *(base folder, glob)* pair re-resolved on every run, matched by `PatternMatcher` — the exclude
  field's `Matcher` and `PathUtilities.Comparison`, in the include direction, plus one documented
  extension: a pattern matching a *directory's* relative path takes that directory's whole subtree
  (what `DirPrefix*` means). The scan resolves each pattern independently of the path-input
  merge/overlap logic, so a base folder that is also a path input becomes a second top-level name via
  `AllocateRootName`; excludes still win over a match; the base folder is emitted even when nothing
  matched, and a match-free pattern is a `PatternMatchedNothing` **warning**, never an error — there
  may be no logs today, and a pattern that quietly backs up nothing is the failure a backup tool must
  not have.
- **`tests/Enigma.Backup.Core.Tests/Fixtures/` is evidence, not test input — never regenerate it.**
  It holds two archives real builds wrote, an encrypted one from 1.0.0 and a plain `.tar.zst` from 1.7.0,
  and `GoldenArchiveCompatibilityTests` verifies and restores both on every run. That is the only check that
  can catch a behavioural change in Argon2id or AES-256-GCM arriving through an `Enigma.Core` / BouncyCastle
  bump, or in Zstandard through a `ZstdSharp.Port` one: every other test writes and reads with the *same*
  build, so it agrees with itself whatever lies underneath does. Regenerating a fixture to make a red test pass turns it into a same-version round
  trip, silently deletes the evidence, and leaves "your old backups still open" untested — which is
  why `Fixtures/README.md` says so too. A failure there means archives people already hold can no
  longer be read; investigate what changed underneath.

## Conventions (deliberate, enforced)

- C# 14, `Nullable=enable`, **no implicit usings** — every file declares its own `using` directives,
  **outside** the namespace. This is load-bearing here: it is what keeps the `Enigma.Core` NuGet
  package's namespace unambiguous against this solution's `Enigma.Backup.Core`.
- File-scoped namespaces, Allman braces, `I`-prefixed interfaces, `_camelCase` private fields.
- **No MVVM source generators.** Explicit `ObservableObject` properties with the `field` keyword +
  `SetProperty`, and get-only `RelayCommand`/`AsyncRelayCommand` properties initialized in the
  constructor. Never `[ObservableProperty]` / `[RelayCommand]`.
- **Compiled bindings**: every view root and `DataTemplate` needs `x:DataType`.
- **UI strings are hardcoded English** — an explicit decision for this app; no `.resx`.
- **Central Package Management**: versions live only in `Directory.Packages.props`; `.csproj` files
  reference packages without a `Version`. The Avalonia set is version-coupled — bump it as a unit, and
  `Enigma.Avalonia.Desktop` belongs to it: check in its release notes which Avalonia it was tested on
  before moving either. `Enigma.Core` comes from Core's own pin alone, and
  `GoldenArchiveCompatibilityTests` is what guards a move of it.
- **New extension methods use C# 14 `extension(...)` blocks**, not the legacy `this`-parameter form
  (the sibling repos Draw/HardCopy still use the old form — don't copy it across).
- Tests are `tests/<Project>.Tests` (xUnit v3, `xunit.v3` package, MTP via `global.json`). Desktop
  tests are headless ViewModel tests only — no UI automation. The bare `.Tests` is this repository's
  name on purpose, where the house one is `.UnitTests`: there is one test project per production project
  and no `.IntegrationTests` beside it, so don't rename them or add one. A test that runs several real
  parts together goes in the `Integration/` folder of the project whose container it builds, as
  `WindowEndToEndTests` does.

## Workflow

Tracked work follows the house `dev-workflow` skill: one branch per phase
(`feature/feature-3e11-phaseNN-<slug>`), status flipped in `docs/roadmap.md` + the plan file, a
completion record in `docs/done/<ID>.md`, and **commits are left to the user** — never commit.

Note that `feature/feature-3e11-phase01-scaffolding` is the repository's initial branch (the root
commit), so there is no base branch to fork later phases from other than the current `HEAD`.

## Environment notes

- The GUI runs on this Linux machine (Wayland + XWayland, `DISPLAY=:1`): launching the app and
  screenshotting it (e.g. `spectacle -b -n -f -o out.png`) works, so verify UI changes for real.
  Kill the process by PID afterwards — a `pkill -f` pattern that matches the launching shell will
  kill the shell too.
- The app icon `src/Enigma.Backup.Desktop/Assets/enigma-backup.ico` (ten PNG frames, 16–256 px) and
  `enigma-backup.png` (its 256-px frame) are the final art, copied byte for byte from the user's
  `Branding/Apps/final3/backup` set (no tile: the drawing fills a transparent frame), whose SVG masters live
  outside this repository. So are the eight `packaging/linux/icons/` PNGs, which are the `.ico`'s frames
  of their size. Replace them from there, never by re-rendering here.
