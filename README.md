# Enigma.Backup

[![License: MIT](https://img.shields.io/badge/license-MIT-green.svg)](LICENSE.md)

A cross-platform desktop backup tool for Windows and Linux. It packs any number of selected files
and folders into a single compressed — optionally password-encrypted — archive, restores them again,
and verifies what it wrote.

> **What's new in 1.9.0** — a backup you can rely on. **Verify** now reads an archive to its end, the way a
> restore does, and a setting does it after every backup. A file that fails half-way, on either side, is a
> question instead of the end of the run, and an archive has its real name only once it is safely on the disk.
> The archive container and the profiles are untouched, so all your archives still open. See
> [RELEASENOTES.md](RELEASENOTES.md).

## Capabilities

- **Reusable profiles** — the input paths, output folder, compression and encryption choices of a
  backup, stored as JSON in the per-user config folder, with import/export.
- **Full backups** — one timestamped archive per run: `<Profile>_yyyy-MM-dd_HHmmss.tar.zst`
  (or `.tar.gz`, or `.zip`), plus `.enc` when encrypted, and a `.sha256` sidecar.
- **Streaming pipeline** — `scan → tar → compress → [encrypt] → file` in a single pass, so archive
  size is bounded by disk, not memory.
- **Optional encryption** — AES-256-GCM in chunked segments, key derived with Argon2id; the
  password is prompted per run and never stored.
- **Restore and verify** — restore from the app with conflict handling, and check an archive long after it was
  written: against its sidecar, and by reading its contents to the end as a restore would, without writing
  anything. A setting does the same after every backup.
- **Pattern inputs** — a base folder plus a glob (`/var/log` + `*.log`, or `DirPrefix*`), worked out
  again on every run rather than fixed when you add it. `*` matches inside one folder level and `**`
  at any depth; a pattern that matches a folder's name takes that folder with everything in it.
- **A plain `.zip`, when you want one** — a third choice under *Compression* that writes an ordinary
  zip any file manager opens without this app. It can never be encrypted, and the app says so instead
  of offering something that only looks like protection.
- **Glob excludes**, live progress with cancel, and a per-error Skip / Retry / Abort policy with an
  end-of-run summary of everything skipped.
- **Light, dark, or whatever the system asks for** — chosen on the **Settings** page (the gear in the
  title bar or at the foot of the rail), applied the moment you pick it and remembered afterwards. The
  title bar also has a button that switches between light and dark. The same page opens the
  folder your profiles and preferences live in, and its **About** card says which version you are
  running.
- **A safety net** — an unexpected error is shown in a dialog that says the app is still running, with
  the details one click away for a bug report, instead of the app vanishing.

## Installing

Download the zip for your platform from the release, unpack it anywhere, and run the single
executable inside — `app.ico` beside it is the app's icon, for a shortcut or a launcher to point at.
It is self-contained — **no .NET runtime needs to be installed.**

| Platform | Zip | Run |
|----------|-----|-----|
| Windows x64 | `Enigma.Backup-1.9.0-win-x64.zip` | `Enigma.Backup.Desktop.exe` |
| Linux x64 | `Enigma.Backup-1.9.0-linux-x64.zip` | `./Enigma.Backup.Desktop` |

The zip needs no installer and writes nothing outside your home directory. To uninstall, delete the
executable and its `app.ico` and — if you want your profiles gone too — the config folder listed below.
On Windows you can also build an MSI from a clone of this repository (see *Windows installer* below).

If the Linux binary is not executable after unpacking (some archivers drop the permission bit),
`chmod +x Enigma.Backup.Desktop`.

### Linux: into your application launcher

From a clone of this repository, `packaging/linux/install.sh` builds the app and installs it for you
alone — no root, nothing outside your home directory — with a launcher entry, its icon, and an
`enigma-backup` command in `~/.local/bin`. Run it again to upgrade in place.

```bash
./packaging/linux/install.sh                        # build with the .NET runtime bundled, then install
./packaging/linux/install.sh --framework-dependent  # smaller; needs an installed .NET 10 runtime
./packaging/linux/install.sh --from <dir>           # install a directory you already published
./packaging/linux/uninstall.sh                      # remove exactly what install.sh wrote
```

Building needs the .NET 10 SDK; `--from` needs nothing but the published folder (for instance an
unpacked release zip). Neither script ever touches `~/.config/Enigma.Backup` — your profiles and
preferences survive an uninstall — nor any backup you wrote.

## Using it

The window has a narrow rail on the left — hover an icon for its name — that switches between its
pages: **Backup**, **Verify & Restore** and **Profiles**, with **Settings** at its foot. At the right of
the title bar are three buttons: the other theme, **About** and **Settings**. **Backup** comes first, in
two sections, top to bottom. **Input** starts with a choice: **Files and folders**, picked on the page for
this backup only, or **A profile** saved on the Profiles page. `Choose…` lists your profiles in a large
dialog, with a summary of the selected one: type part of a name, a folder or a pattern to find it, and
press Enter. The page then shows what the chosen profile backs up, as last
saved, and **Output** its folder and options, without letting you change them here. The page opens on
**A profile** when you have one. For files and folders:

1. **Input → Files, folders and patterns to back up** — `Add files…`, `Add folder…`, or drop them on
   the page. Overlapping entries are merged automatically when the backup runs. `Add pattern…` adds
   a rule instead of a path: pick the folder it applies to, type the glob, and the row reads
   `folder ▸ pattern`. It is re-resolved on every run, so a pattern that matches nothing today simply
   says so in the run summary.
2. **Input → Exclude patterns** — optional, and hidden until you switch them to `Shown`: globs applied
   during the scan, such as `**/bin/**`, `*.log` or `**/node_modules/**`. The switch only shows and hides
   them; the card says how many apply, and a profile that has some opens with them shown.
3. **Output → Save backups in** — the output folder. It is always excluded from the backup itself, so
   pointing it inside an input folder is safe.
4. **Output → Compression** — Zstandard (`.tar.zst`, the default: faster and smaller), gzip
   (`.tar.gz`, readable by anything), or Zip (`.zip`, which any file manager opens without this app —
   at the cost of two-second timestamps, no Unix permission bits, and no encryption).
5. **Output → Encrypt with a password** — switch it on to get AES-256-GCM encryption. You are
   prompted for the password each run, with a confirmation field; it is never saved anywhere. Choosing
   Zip switches it off and greys it out, with the reason on the card.
6. **Back up** — the accent button at the foot of the page, always in view; while it is greyed out,
   the line beside it says what it still needs. It runs the backup in a dialog over the window that
   shows the phase, the current file, the percentage and `Cancel`. When the run ends, the same dialog
   turns to the outcome: how it went, the counts, the duration, the output path, and a prominent list
   of anything skipped — including any pattern that matched nothing. `Close` puts it away.
7. **Profiles** is a page of its own: the same searchable list as `Choose…`, with a summary of the
   selected profile. A profile is the same Input and Output, saved under a name to run again from the
   Backup page. `New…`, `Edit…` (or Enter, or a double-click) and `Duplicate…` open it in a form of its
   own, where the name can be changed too; `Save` closes the form, and leaving it with unsaved changes
   asks first. `Delete…`, `Import…` and `Export…` are beside them.
8. **Verify & Restore** is a page of its own on the rail, because neither one reads anything from a
   profile: **Verify…** checks an archive against its sidecar and reads its contents to the end,
   **Restore…** asks for an archive and a destination. An unencrypted archive that no longer matches its
   sidecar is not restored before you have said so. Both run in the same dialog as a backup.
9. **Settings** — the gear in the title bar or at the foot of the rail: the theme, the window itself (under
   *Shell*: the side the rail is on, its icons' size and titles, what the title bar shows, and on Linux how
   round the corners are), whether each archive is checked after it is written (off by default, because the
   whole archive is read again), an `Open folder` button on the folder your profiles and preferences are
   kept in, and **About** — the version, the build it was cut from, and the copyright.

If a file cannot be read, the run stops and asks: **Skip**, **Retry** or **Abort**, with an
*apply to all further errors* option. A file that fails half-way, on a bad sector for one, can only be
skipped in part: what was read of it stays in the archive, with zeros for the rest, and the outcome lists it
as damaged. Aborting — like cancelling — deletes the partial archive, so a
half-written backup is never left behind; should the file refuse to be deleted, the outcome names it.
Closing the window during a backup does not do that: the unfinished archive stays in the output folder,
under a name that ends in `.partial`. Use `Cancel` first.

If something goes wrong that the app did not see coming, it does not just close: a **Something went
wrong** dialog says what happened and that the app is still running, with the technical details behind a
*Details* expander and a **Copy details** button for a bug report. If the app fails while it is still
starting, the same dialog appears in a small window of its own, and closing it ends the app.

Profiles live in `%APPDATA%\Enigma.Backup\profiles` on Windows and
`~/.config/Enigma.Backup/profiles` on Linux, one `.json` file per profile. The app's own preferences
sit in `settings.json` beside that folder. It appears the first time you change one, and deleting it
simply returns the app to its defaults. `Settings` names that folder and has an `Open folder`
button that shows it in your file manager — making it first if you have not saved anything yet.

What the app did — each run, how it ended, what it left out, and any error — is also written to
`logs/enigma-backup.log` in the same folder. The log names files and folders, never a password, and is
sent nowhere. It is kept small: at most five files of 1 MiB, the oldest replaced first.

## What a backup run writes

A run produces exactly two files in the output folder:

```
Documents_2026-08-01_143012.tar.zst          the archive
Documents_2026-08-01_143012.tar.zst.sha256   its checksum
```

With Zip selected it is the same pair under a different name — `Documents_2026-08-01_143012.zip` and
`Documents_2026-08-01_143012.zip.sha256`.

While it is being written, the archive's name ends in `.partial`. It gets its real name once it is complete
and on the disk, so when the app says a backup is made, the drive can be unplugged. On Linux only you can read
a new archive (mode `600`), whatever its folder allows, because it may hold files that others may not see; use
`chmod` on it to share it.

Encrypted runs add `.enc` to the archive name (`…tar.zst.enc`, with the sidecar alongside it as
`…tar.zst.enc.sha256`). Nothing is ever overwritten or pruned — the timestamp makes each run a new
pair of files, and deleting old ones is up to you.

## Restoring without Enigma.Backup

**Unencrypted archives are ordinary files** — a tar, or a zip. The app is a convenience, not a
dependency: if you ever lose it, any standard tool will unpack your data.

```bash
# gzip
tar -xzf Documents_2026-08-01_143012.tar.gz -C ./restored

# Zstandard, with a tar that speaks zstd
tar --zstd -xf Documents_2026-08-01_143012.tar.zst -C ./restored

# Zstandard, with any tar
zstd -dc Documents_2026-08-01_143012.tar.zst | tar -xf - -C ./restored

# Zip — Deflate, no encryption, so anything opens it
unzip Documents_2026-08-01_143012.zip -d ./restored
```

Past 4 GiB a zip needs the format's 64-bit fields, which every current tool reads. The `unzip` of most Linux
systems unpacks such an archive completely too, but may then end with *invalid zip file with overlapped
components (possible zip bomb)*. That is a false alarm: its check gets those fields wrong.

The sidecar is in `sha256sum` format, so it verifies with the standard tool — run it from the folder
holding the archive:

```bash
sha256sum -c Documents_2026-08-01_143012.tar.zst.sha256
```

On Windows, a `.zip` needs nothing at all — Explorer opens it by double-click; 7-Zip opens `.tar.gz`
directly and `.tar.zst` with the Zstandard-enabled build. The checksum can be compared against
`certutil -hashfile <archive> SHA256`.

**Encrypted archives (`.enc`) need Enigma.Backup** — or an implementation of its container format.
They are not a standard format: the `EBK1` container is specified in full in
[docs/plan/FEATURE-3E11.md](docs/plan/FEATURE-3E11.md), down to the header layout and per-chunk
framing, so the data is recoverable from the specification alone. **If you lose the password, the
data is gone** — there is no recovery path, by design.

## Layout

```
src/Enigma.Backup.Core       net10.0 library — profiles, scanning, archive pipeline, crypto (no UI)
src/Enigma.Backup.Desktop    net10.0 Avalonia 12 desktop app — MVVM layer over the core
tests/Enigma.Backup.Core.Tests
tests/Enigma.Backup.Desktop.Tests
packaging/windows            publish.ps1 / publish.bat — a plain ReadyToRun publish; buildmsi.ps1 / buildmsi.bat — the MSI
packaging/linux              publish.sh, and the per-user install.sh / uninstall.sh with the launcher entry and icons
docs/                        roadmap, per-item plans, completion records, release runbook
```

## Built on

| Dependency | What it provides |
|---|---|
| [.NET 10](https://dotnet.microsoft.com/) | the runtime; the core targets `net10.0` because the archive pipeline is built on `System.Formats.Tar` |
| [Avalonia 12](https://avaloniaui.net/) | the cross-platform UI framework (with its Fluent theme and the Inter font) |
| [Enigma.Avalonia.Desktop](https://www.nuget.org/packages/Enigma.Avalonia.Desktop) | the house control library — the theme, the in-window dialog / overlay / notification hosts, the file and folder pickers, the setting cards and typed editors |
| [Enigma.Icons](https://www.nuget.org/packages/Enigma.Icons) · [.Phosphor](https://www.nuget.org/packages/Enigma.Icons.Phosphor) · [.Avalonia](https://www.nuget.org/packages/Enigma.Icons.Avalonia) | the icons across the window and the dialog headers. The glyphs are [Phosphor Icons](https://phosphoricons.com/), MIT-licensed upstream |
| [Enigma.Core](https://www.nuget.org/packages/Enigma.Core) | AES-256-GCM and Argon2id, over BouncyCastle |
| [ZstdSharp.Port](https://www.nuget.org/packages/ZstdSharp.Port) | Zstandard compression (gzip comes from the BCL) |
| [CommunityToolkit.Mvvm](https://www.nuget.org/packages/CommunityToolkit.Mvvm) · [Microsoft.Extensions](https://www.nuget.org/packages/Microsoft.Extensions.Hosting) | the MVVM layer, and hosting, DI, logging and glob matching |

Versions are pinned centrally in `Directory.Packages.props`; the Avalonia set — the control library
included — is version-coupled and moves as a unit.

## Building

Requires the .NET 10 SDK (pinned in `global.json`).

```bash
dotnet restore Enigma.Backup.slnx
dotnet build Enigma.Backup.slnx
dotnet test --solution Enigma.Backup.slnx      # xUnit v3 on the Microsoft Testing Platform
dotnet run --project src/Enigma.Backup.Desktop
```

The build treats warnings as errors and enforces the repository `.editorconfig` at build time.

### Publishing the release zips

```bash
./publish.sh                 # both runtimes
./publish.sh linux-x64       # just one
```

```powershell
./publish.ps1                # both runtimes
./publish.ps1 -Rid win-x64   # just one
```

Each produces a self-contained, single-file build in `artifacts/publish/<rid>/` and zips it to
`artifacts/Enigma.Backup-<version>-<rid>.zip`. The version comes from `<Version>` in
`Directory.Build.props`, so the zip name cannot disagree with the binary inside it. Cross-publishing
works in both directions, with one caveat: build the **linux-x64** zip from Linux, because
PowerShell's `Compress-Archive` stores no Unix file mode and the extracted binary would lose its
executable bit.

The full release procedure is in [docs/RELEASE.md](docs/RELEASE.md).

### A plain publish

`packaging/` holds the publish every Enigma app has: a Release build compiled ReadyToRun, which starts
faster and runs on an installed .NET 10 runtime. Each script runs from any directory and exits with
`dotnet`'s exit code.

```powershell
.\packaging\windows\publish.ps1     # or packaging\windows\publish.bat from cmd
```
```bash
./packaging/linux/publish.sh
```

They run `dotnet publish src/Enigma.Backup.Desktop -c Release -r <win-x64|linux-x64> -p:PublishReadyToRun=true`,
and the result lands in `src/Enigma.Backup.Desktop/bin/Release/net10.0/<rid>/publish/`, with `app.ico`
beside the executable. The release zips above are something else: self-contained and single-file.

### Windows installer

`packaging\windows\buildmsi.ps1` (or `buildmsi.bat`, from a `cmd` prompt) builds
`artifacts\Enigma.Backup.X.Y.Z.msi` in one step:

1. it runs `git clean -dxf`, which deletes **every file git does not track**: build output,
   `artifacts\`, IDE folders, and any new file you have not added yet;
2. it publishes with `packaging\windows\publish.ps1`, the plain publish above;
3. it packages the result, uncompressed, with Enigma.Msi. A copy of Enigma.Msi's worker is in
   `packaging\windows\Enigma.Msi.Worker\`.

The MSI installs **Enigma Backup** for all users in `%ProgramFiles%\Enigma Backup`, with a shortcut on
the desktop and one in the program menu. It replaces an earlier version installed from an MSI. The
version is the one in `Directory.Build.props`. Building it needs Windows and the WiX CLI
(`dotnet tool install --global wix`) as well as the .NET 10 SDK; the installed application needs the
.NET 10 runtime.

```powershell
.\packaging\windows\buildmsi.ps1
# Under Windows PowerShell's default execution policy, which refuses local scripts:
powershell -ExecutionPolicy Bypass -File packaging\windows\buildmsi.ps1
```

## Security

For how to report a vulnerability, see [SECURITY.md](SECURITY.md).

## License

MIT — see [LICENSE.md](LICENSE.md).
