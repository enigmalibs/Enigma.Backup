# Enigma.Backup v1.10.0 Release Notes

This release gives the app **a window of its own**, the one the Enigma apps now share, and lets you arrange it:

- the title bar belongs to the app, with its icon, its title and three buttons;
- the navigation bar can be on any side, with or without titles;
- a **Shell** section on the Settings page holds all of that.

Nothing about your backups changes. The `EBK1` container version byte has not moved, and profiles are written exactly
as 1.9.0 wrote them.

## What is new

- **Three buttons in the title bar.** One switches between the light and the dark theme, one opens **About**, and one
  goes to the **Settings** page, which the navigation bar still leads to as well. They are greyed out while a dialog
  is open.
- **The window is yours to arrange**, under **Settings → Shell**:
  - the navigation bar on the left, on the right, at the top or at the bottom;
  - small or large icons, with their titles or without;
  - the title bar's icon, title and each of its three buttons, shown or hidden;
  - on Linux, how round the window's corners are, from 0 to 16 pixels. Windows draws its own corners.
- **The password prompt uses the same fields as the rest of the app.** Two passwords that differ are said in red
  under the second one.

Each change is on screen at once and is there the next time the app starts. If you change nothing, the navigation bar is
on the left with small icons, as before.

## Behaviour that changes

- **The app draws its own title bar**, on Linux and on Windows, instead of the system's. Drag it to move the window and
  double-click it to maximise.
- **The switch in the title bar picks light or dark.** If the app was following the system, it stops doing so. Choose
  *System* on the Settings page to have that back.
- **A dialog covers the whole window below the title bar**, the navigation bar included, as it did.

## Known issues

- **The new window has not been tried on Windows yet.** The Windows build was made and inspected, not run. If moving,
  snapping or resizing the window does not work as it should there, please report it.
- **On Linux, a window close to its smallest size has a thin line past its corners**, where its border is drawn too
  long. Nothing else is affected, and a slightly larger window does not have it.
- **Closing the window during a backup leaves the unfinished archive in the output folder**, named `….partial`. Use
  **Cancel** first, which deletes it.

## Files

- **`settings.json` has a new `shell` block.** 1.9.0 ignores it, and drops it if you change a setting there.
- **Profiles and archives are unchanged.**
- **The release zips and the MSI are unchanged in shape.** `packaging\windows\buildmsi.ps1` takes the version from
  `Directory.Build.props`, so it builds `Enigma.Backup.1.10.0.msi`. An installed 1.9.0 is replaced.

## Dependencies

- `Enigma.Avalonia.Desktop` 1.4.0 → 1.6.0, which brings the window. Avalonia stays at 12.2.2.
- `dotnet list package --outdated` has nothing else to offer, and `dotnet list package --vulnerable
  --include-transitive` reports no known vulnerability in any of the four projects.

## Compatibility

- **The `EBK1` container version byte is unchanged.** Encrypted archives written by 1.0.0 through 1.9.0 open, verify
  and restore here, and 1.9.0 reads what this version writes: the code that writes archives has not changed.
- **Windows x64** and **Linux x64**, still shipped as self-contained single-file zips that need no installed
  .NET runtime, plus the MSI for a Windows machine that has the .NET 10 runtime.

# Enigma.Backup v1.9.0 Release Notes

This release is about **trusting the archive**. A full review of the code looked for ways in which a backup could
be less than it seems, or a restore could give up too early, and this release fixes what it found:

- **Verify** reads an archive to its very end, the way a restore does, and can do so after every backup;
- one bad file no longer ends a backup or a restore: it is a question, and the rest goes on;
- a backup says "Done" only when everything it should hold is in it, and safely on the disk.

The archive formats have not changed: the `EBK1` container version byte has not moved, and profiles are written
exactly as 1.8.0 wrote them.

## What is new

- **Verify checks that an archive can be restored.** It used to compare the checksum and, for an encrypted
  archive, authenticate its blocks. It now also reads every file in the archive, and writes nothing. It works
  without the `.sha256` file too, and says what that does and does not prove.
- **Check each archive after writing it**, a new switch on the **Settings** page, reads every backup back as soon
  as it is written. It is off by default, because it makes a backup take longer.
- **A changed archive is noticed before it is restored.** If an unencrypted archive no longer matches its `.sha256`
  file, the app asks before it writes anything.
- **A restore asks about what it cannot write**: skip it, try again, or stop the restore, as a backup always did. A
  full disk or a name the drive refuses used to end it. Retry goes on where the writing stopped.
- **A file that stops being readable half-way is a question too.** Retry opens it again and goes on from the same
  place. Skip keeps the part that could be read, and the outcome lists the file and how much of it is good.

## Behaviour that changes

- **An archive is called `<name>.partial` until it is finished** and flushed to the disk. When the app says a
  backup is made, the drive can be unplugged.
- **A backup that lacks something is no longer a green "Done".** If a file shrank while it was read, or a pattern
  matched nothing, the outcome is amber and says so first.
- **Named pipes, sockets and devices are left out**, each with a warning. A pipe in a folder used to make a backup
  wait forever, and Cancel did not help. Links to files are still followed, and the outcome now mentions them.
- **On Linux, only you can read a new archive** (mode `600`), because it may hold files that others may not see.
  Use `chmod` to share it.
- **The log lists what a run left out**, with the reasons, and its warnings. It used to have one sentence per run.

## Fixes

- **A `.tar.gz` that was cut short could restore as if it were complete**, and replace a good file with the
  beginning of an old one. Every kind of archive is now read to its end, and a file gets its real name only when
  all of it has come.
- **A file name with a backslash ended a restore on Linux.** It now comes back under its own name. A name that
  cannot be written costs that one file, and a backup warns about names that Windows could not restore.
- **A file name with a line break made the rest of a `.tar` archive unreadable to the app.** New archives do not
  have the problem. For old ones, see *Known issues*.
- **A password with accents works from any keyboard.** The same letter can be typed as one character or as two,
  depending on the system, and an archive made on one could refuse its password on another.
- **Cancel works while the key is being derived** from the password.

## Known issues

- **An archive written by 1.8.0 or earlier that holds a file name with a line break** still cannot be restored past
  that file by the app. `tar` unpacks it completely if it is not encrypted. The app cannot decrypt an archive
  without unpacking it, so an encrypted one gives back only what comes before that file.
- **Closing the window during a backup leaves the unfinished archive in the output folder.** It is now named
  `….partial`, so it can no longer be taken for a backup. Use **Cancel** first, which deletes it.

## Files

- **`settings.json` has one new entry**, for the check after a backup. 1.8.0 ignores it.
- **New `.tar.zst` archives are 4 bytes longer**: they carry Zstandard's own checksum, so damage shows even without
  the `.sha256` file. Every Zstandard tool reads it.
- **Profiles are unchanged** (`formatVersion` 1 unless a pattern input or Zip asks for 2).
- **The release zips and the MSI are unchanged in shape.** `packaging\windows\buildmsi.ps1` takes the version from
  `Directory.Build.props`, so it builds `Enigma.Backup.1.9.0.msi`. An installed 1.8.0 is replaced.

## Dependencies

- **No package has moved since 1.8.0.** `dotnet list package --outdated` has nothing to offer, and
  `dotnet list package --vulnerable --include-transitive` reports no known vulnerability in any of the four
  projects.

## Compatibility

- **The `EBK1` container version byte is unchanged.** Encrypted archives written by 1.0.0 through 1.8.0 open, verify
  and restore here.
- **1.8.0 and 1.9.0 read each other's archives**, in all five kinds. This was tested with both versions.
- **Zip files over 4 GiB work, and always did.** The notes of the release that brought zip said there was no
  "Zip64"; past 4 GiB there is.
- **Windows x64** and **Linux x64**, still shipped as self-contained single-file zips that need no installed
  .NET runtime, plus the MSI for a Windows machine that has the .NET 10 runtime.

# Enigma.Backup v1.8.0 Release Notes

This release makes Enigma.Backup **easier to use with many profiles**, and simpler to look at with few:

- a profile is found by typing part of its name, a folder or a pattern, instead of scrolling a drop-down;
- a profile is edited in a form of its own, which never throws away a change without asking;
- the exclude patterns are out of the way until you want them.

Every package the app is built on is at its latest version too. The archive formats have not changed: the
`EBK1` container version byte has not moved, and profiles are written exactly as 1.7.0 wrote them. Two
archives written by real releases, an encrypted one from 1.0.0 and a plain one from 1.7.0, are now verified
and restored byte-for-byte on every build.

## What is new

- **Choose a profile in a large dialog.** On the **Backup** page, `Choose…` lists every profile beside a
  summary of the selected one: what it backs up, where, and how. Type to search, move with the arrow keys and
  press Enter, or double-click. With 200 profiles, the dialog opens in about a fifth of a second.
- **The Profiles page shows the same list**, over the whole page, instead of a drop-down.
- **A profile is edited in a form.** `New…`, `Edit…` and `Duplicate…` open it over most of the window. The
  name is a field of the form, so renaming is part of editing. A name that cannot be used says why.
- **Nothing you typed is lost by accident.** Leaving a form with unsaved changes asks first, and a save that
  fails keeps the form as it was.
- **Exclude patterns are hidden until you need them.** They are behind a switch, wherever a backup or a
  profile is edited. A profile that has some opens with them shown, and the switch's card says how many are in
  force even while they are hidden.

## Behaviour that changes

- **`Save as…` and `Rename…` are gone.** `Duplicate…` makes a copy under a new name, and `Edit…` changes the
  name.
- **Files dropped on the Profiles page are taken only while a form is open.** Without one, there is no
  profile to add them to.

## Known issue

- **Closing the window during a backup leaves the unfinished archive in the output folder**, under its normal
  name and without its `.sha256` file. Earlier versions do the same. Use **Cancel** first, which deletes it.

## Files

- **Nothing stored has changed.** Profiles are written exactly as 1.7.0 wrote them (`formatVersion` 1 unless
  a pattern input or Zip asks for 2), and `settings.json` and the log are as they were. Whether the exclude
  patterns are shown is not stored.
- **The release zips are unchanged in shape**: the executable and `app.ico`.
- **The MSI is unchanged in shape**: `packaging\windows\buildmsi.ps1` takes the version from
  `Directory.Build.props`, so it builds `Enigma.Backup.1.8.0.msi` with no change of its own. An installed
  1.7.0 is replaced rather than joined, because the upgrade code has not moved.

## Dependencies

- **Enigma.Avalonia.Desktop 1.3.0 → 1.4.0**, and with it the **Avalonia set 12.1.4 → 12.2.2** (`Avalonia`,
  `Avalonia.Desktop`, `Avalonia.Themes.Fluent`, `Avalonia.Fonts.Inter`), which 1.7.0 had held back.
- **Enigma.Icons 1.0.0 → 1.1.1** (`Enigma.Icons`, `Enigma.Icons.Phosphor`, `Enigma.Icons.Avalonia`).
- **Enigma.Core 2.0.0 → 3.0.1**, a major version. It derives the keys and encrypts the archives, and the
  1.0.0 archive in the test suite still opens with it.
- **ZstdSharp.Port 0.8.8 → 0.9.1**, held back by 1.7.0 until old and new archives were tested against each
  other. They are now, and each version reads what the other writes.
- **Microsoft.Extensions 10.0.16 → 11.0.1** (`Hosting`, `DependencyInjection`,
  `DependencyInjection.Abstractions`, `FileSystemGlobbing`), a major version, also held back by 1.7.0. The
  app itself still targets .NET 10.
- `dotnet list package --outdated` has nothing left to offer, and
  `dotnet list package --vulnerable --include-transitive` reports no known vulnerability in any of the four
  projects.

## Compatibility

- **The `EBK1` container version byte is unchanged.** Encrypted archives written by 1.0.0 through 1.7.0 open,
  verify and restore here.
- **Profiles are unchanged in both directions**: everything 1.7.0 wrote opens here, and everything this build
  writes opens in 1.7.0.
- **Archive naming, the `.sha256` sidecar format and the `.zip` format are unchanged.**
- **Windows x64** and **Linux x64**, still shipped as self-contained single-file zips that need no installed
  .NET runtime, plus the MSI for a Windows machine that has the .NET 10 runtime.

## Version

- Minor release: **1.8.0**. It changes how profiles are chosen and edited, and nothing already released
  breaks: the `EBK1` byte, archive naming, the sidecar format, both profile versions, the config folder and
  the MSI's upgrade code are untouched.

---

# Enigma.Backup v1.7.0 Release Notes

This release makes Enigma.Backup **more dependable when something goes wrong**. A code review of the whole
app listed 36 points, and every one is fixed here. The ones you can notice:

- a restore never leaves half a file under a real name, and never costs you the file it was replacing;
- the window stays responsive during a run, however many files there are, and **Cancel** answers at once;
- an error says which side failed, the file being read or the archive being written;
- the app keeps a log, so a backup that failed last night can still be explained this morning.

The archive formats have not changed. The `EBK1` container version byte has not moved, profiles are
written exactly as 1.6.0 wrote them, and the real 1.0.0 archive checked into the test suite is still
verified and restored byte-for-byte on every build.

## What is new

- **A log file.** Each run, how it ended and any error are written to `logs/enigma-backup.log`, in the
  folder the **Settings** page opens. It names files and folders, never a password, and is sent nowhere. It
  is kept to five files of 1 MiB at most.
- **Restores write whole files only.** Each file is written under a temporary name beside its destination
  and takes its real name once it is complete. A cancel, a full disk or a damaged archive part-way leaves
  the file that was already there as it was.
- **The window no longer freezes.** The whole of a run now works away from the window, and the window shows
  the latest progress instead of catching up with every file. In a test on 60,000 small files, a click
  used to wait up to 5 seconds. It now waits less than a tenth of one.
- **Clearer errors.** A full output disk used to be blamed on whichever file was being read. The outcome now
  says that the archive could not be written, and why. Failures of the disk or of permissions are worded by
  the app instead of repeating the system's message.
- **Nothing fails silently.** The outcome now lists a date or a permission the destination refused, a
  permission that could not be read during a backup, and an unfinished file that could not be deleted.
- **Two backups in the same second no longer clash.** The second one takes the next free name, and neither
  can delete the other's archive.
- **Verify asks for the password first.** Checking an encrypted archive used to read all of it, ask, and
  read it again. Without a password, only the checksum is compared, as before.
- **Long outcomes open at once.** A run that left out thousands of files froze the window while it listed
  them.
- **Faster scans with excludes.** On two trees of 50,000 to 60,000 entries with five exclude patterns, the
  scan took about half the time.
- **Smaller things.** Icons side by side are drawn to one scale, buttons grow with their text, and the text
  that should be monospaced is so on Windows too.

## Security

- **A restored file is private from the start** (Linux). A file archived as readable by you alone could be
  read by others while it was being written. It is now created for you alone, and gets its archived
  permissions once it is complete. A `.zip` holds no permissions, so its files are created with the default
  ones.
- **An encrypted archive can no longer ask for unlimited work.** Its header says how the key is derived, and
  could demand 4 GiB of memory and 10,000 passes. The limits are now 1 GiB, 64 passes, 16 lanes and 64 MiB
  chunks, and **Cancel** no longer waits for the derivation.
- **A file far too large to be a profile, a checksum file or the settings is refused by its size**, over
  1 MiB, instead of being loaded first.
- **The folder you start the app from no longer configures it.** An `appsettings.json` there used to be read
  as the app's own.

## Behaviour that changes

- **Restoring over a symbolic link replaces the link** with the file. It used to write through it, to the
  file it points at.
- **A file in a folder you cannot write to can no longer be overwritten** by a restore, even if you can write
  to the file itself.
- **An encrypted archive that asks for more than the limits above is refused.** No release of this app has
  ever written one: they all use 64 MiB, 3 passes, 4 lanes and 1 MiB chunks.

## Known issue

- **Closing the window during a backup leaves the unfinished archive in the output folder**, under its normal
  name and without its `.sha256` file. Earlier versions do the same. Use **Cancel** first, which deletes it.

## Files

- **New: the `logs/` folder**, beside `settings.json` and `profiles/`. Deleting it is safe.
- **Nothing else stored has changed.** Profiles are written exactly as 1.6.0 wrote them (`formatVersion` 1
  unless a pattern input or Zip asks for 2), and `settings.json` still holds the theme and nothing else.
- **The release zips are unchanged in shape**: the executable and `app.ico`.
- **The MSI is unchanged in shape**: `packaging\windows\buildmsi.ps1` takes the version from
  `Directory.Build.props`, so it builds `Enigma.Backup.1.7.0.msi` with no change of its own. An installed
  1.6.0 is replaced rather than joined, because the upgrade code has not moved.

## Dependencies

- **Microsoft.Extensions 10.0.14 → 10.0.16** (`Hosting`, `DependencyInjection`,
  `DependencyInjection.Abstractions`, `FileSystemGlobbing`).
- **xunit.v3 4.0.3 → 4.0.4** (tests only).
- **Microsoft.Extensions 11.0.1 is held back.** It is a major version from the .NET 11 line, and this app
  targets the .NET 10 runtime.
- **ZstdSharp.Port stays on 0.8.8.** 0.9.1 is out and brings a new version of Zstandard itself, the code that
  writes and reads every default backup. That move deserves its own tests between old and new archives.
- **The Avalonia set is held back as a unit.** The update available is **12.1.4 → 12.2.2** (`Avalonia`,
  `Avalonia.Desktop`, `Avalonia.Themes.Fluent`, `Avalonia.Fonts.Inter`). Enigma.Avalonia.Desktop 1.3.0,
  still its latest release, is built against 12.1.4, and the set moves with it or not at all.
- `dotnet list package --vulnerable --include-transitive` reports no known vulnerability in any of the four
  projects.

## Compatibility

- **The `EBK1` container version byte is unchanged.** Every encrypted archive written by 1.0.0 through 1.6.0
  opens, verifies and restores here, and the golden 1.0.0 archive in the test suite proves it on every
  build.
- **Profiles are unchanged in both directions**: everything 1.6.0 wrote opens here, and everything this build
  writes opens in 1.6.0.
- **Archive naming, the `.sha256` sidecar format and the `.zip` format are unchanged.**
- **Windows x64** and **Linux x64**, still shipped as self-contained single-file zips that need no installed
  .NET runtime, plus the MSI for a Windows machine that has the .NET 10 runtime.

## Version

- Minor release: **1.7.0**. It adds the log file and changes how a restore writes, and nothing already
  released breaks: the `EBK1` byte, archive naming, the sidecar format, both profile versions, the config
  folder and the MSI's upgrade code are untouched.

---

# Enigma.Backup v1.6.0 Release Notes

Enigma.Backup has a **new window**. The single crowded window is gone. In its place, a narrow rail on
the left switches between four pages:

- **Backup**;
- **Verify & Restore**;
- **Profiles**;
- **Settings**, at the rail's foot.

Each page does one thing and says what it is for in one sentence. A backup, a restore or a
verification now runs in a dialog of its own, from its first file to its outcome. On a wide window,
every page sits in a centred column. The About dialog calls the app **Enigma Backup**, as the window
title and the installer already did.

Nothing about a backup changed. The `EBK1` container version byte has not moved, profiles are written
exactly as 1.5.0 wrote them, and the real 1.0.0 archive checked into the test suite is still verified
and restored byte-for-byte on every build.

## What is new

- **A rail of pages.** The rail shows icons only. Hover one for its name; the page shown is
  highlighted. Each page keeps what it holds while another one is shown, so a half-edited profile is
  still there when you come back to it.
- **Backup** has two sections, **Input** and **Output**, and the **Back up** button at its foot, which
  is always in view. While the button is greyed out, the line beside it says what is still missing.
  **Input** starts with a choice:
  - **Files and folders** — picked on the page, for this backup only. The archives are named
    `Backup_…`.
  - **A profile** — chosen from a drop-down and summed up as last saved: each folder, each pattern,
    and what it leaves out. Its output folder and options are shown greyed out, under *Set by the
    profile*. An unsaved edit on the Profiles page is not part of it.

  The page opens on **A profile** when you have saved one.
- **Profiles** is a page of its own: the drop-down of saved profiles, `New`, `Save`, `Save as…`,
  `Rename…`, `Delete…`, `Import…` and `Export…`, then the same Input and Output as Backup.
- **Verify & Restore** is a page of its own, with one card for each: **Verify…** and **Restore…**.
- **Settings** is a page instead of a dialog. It holds:
  - the theme;
  - the folder your profiles and preferences live in, with `Open folder`;
  - an **About** card with the version, and the button that opens **About**, which is no longer on
    the main window.
- **Runs are shown in a dialog.** It shows the phase, the current file, the percentage and `Cancel`.
  When the run ends, the same dialog turns to the outcome: the counts, the duration, the output path
  and anything skipped. `Close` puts it away. There is no outcome banner and no **Last run** panel any
  more. A question asked during a run (an unreadable file, a restore conflict, a password) appears
  above that dialog.
- **Dropping files** adds them to the list of the page you are on: Backup, while on *Files and
  folders*, or Profiles. Anywhere else, a drop is refused.
- **Centred pages.** On a wide window, each page's header, cards and **Back up** row sit in one column
  of at most 900 px, centred right of the rail. On a narrow window the column fills the page, as
  before.
- **"Enigma Backup" everywhere the app names itself.** The window title is just `Enigma Backup`,
  without the profile's name. The About dialog, the window shown when the app cannot start, and the
  file picker's archive filter now use the same spelling. So do the errors a run can end with: a file
  that is not an archive, and an encrypted archive from a newer version. On Windows, Task Manager and
  the exe's *Properties* name it `Enigma Backup` too; the exe itself is still
  `Enigma.Backup.Desktop.exe`. On Linux, the launcher entry `packaging/linux/install.sh` writes is
  named `Enigma Backup`, and so are the messages of both install scripts; running `install.sh` again
  renames an existing entry in place. The config folder keeps its name (`Enigma.Backup`), so every
  saved profile and preference is still found.
- **A shorter minimum window.** The pages scroll, so the window's minimum height drops to 600 px.

## Files

- **Nothing new is stored, and nothing stored changed.** Profiles are written exactly as 1.5.0 wrote
  them (`formatVersion` 1 unless a pattern input or Zip asks for 2). `settings.json` still holds the
  theme and nothing else. A one-off backup is not saved anywhere.
- **The release zips are unchanged in shape**: the executable and `app.ico`.
- **The MSI is unchanged in shape**: `packaging\windows\buildmsi.ps1` takes the version from
  `Directory.Build.props`, so it builds `Enigma.Backup.1.6.0.msi` with no change of its own. An
  installed 1.5.0 is replaced rather than joined, because the upgrade code has not moved.

## Dependencies

- **xunit.v3 4.0.2 → 4.0.3** (tests only).
- **The Avalonia set is held back as a unit.** The update available is **12.1.4 → 12.1.6** (`Avalonia`,
  `Avalonia.Desktop`, `Avalonia.Themes.Fluent`, `Avalonia.Fonts.Inter`). Enigma.Avalonia.Desktop
  1.3.0, still its latest release, is built against 12.1.4, and the set moves with it or not at all.
- **The Microsoft.Extensions packages stay on 10.0.14.** 11.0.0 is out (`Hosting`,
  `DependencyInjection`, `DependencyInjection.Abstractions`, `FileSystemGlobbing`), but it is a major
  version from the .NET 11 line. This app targets the .NET 10 runtime, whose 10.0.x packages are still
  serviced. That move is a change of its own, not part of a minor release.
- `dotnet list package --vulnerable --include-transitive` reports no known vulnerability in any of the
  four projects.

## Compatibility

- **The `EBK1` container version byte is unchanged.** Every encrypted archive written by 1.0.0 through
  1.5.0 opens, verifies and restores here, and the golden 1.0.0 archive in the test suite proves it on
  every build.
- **Profiles are unchanged in both directions**: everything 1.5.0 wrote opens here, and everything this
  build writes opens in 1.5.0.
- **Archive naming, the `.sha256` sidecar format and the `.zip` format are unchanged.**
- **Windows x64** and **Linux x64**, still shipped as self-contained single-file zips that need no
  installed .NET runtime, plus the MSI for a Windows machine that has the .NET 10 runtime.

## Version

- Minor release: **1.6.0**. The window is reorganised, and nothing already released breaks: the `EBK1`
  byte, archive naming, the sidecar format, both profile versions, the config folder and the MSI's
  upgrade code are untouched.

---

# Enigma.Backup v1.5.0 Release Notes

Enigma.Backup's icon **fills its frame** now. It is the same page with a zip down its spine, in the same
colours and still without a tile, drawn a third larger, so it no longer looks small beside the other
icons on a taskbar, in a launcher or in a shortcut. As before, the sizes up to 32 px use a simplified
drawing, redrawn at the larger size, so the zip stays legible at 16 px.

Nothing about a backup changed. The `EBK1` container version byte has not moved, profiles are written
exactly as 1.4.0 wrote them, and the real 1.0.0 archive checked into the test suite is still verified
and restored byte-for-byte on every build.

## What is new

- **The app icon fills its frame.** The window, the taskbar, the executable, the About dialog, the
  `app.ico` beside the executable, the Windows installer's shortcuts and *Apps & features* entry, and
  the Linux launcher entry all show the larger drawing. The `.ico` still carries the same ten sizes,
  16 to 256 px.

## Files

- **Nothing new is stored, and nothing stored changed.** Profiles are written exactly as 1.4.0 wrote
  them (`formatVersion` 1 unless a pattern input or Zip asks for 2), and `settings.json` still holds the
  theme and nothing else.
- **The release zips are unchanged in shape**: the executable and `app.ico`, which is now the new icon.
- **The MSI is unchanged in shape**: `packaging\windows\buildmsi.ps1` takes the version from
  `Directory.Build.props`, so it builds `Enigma.Backup.1.5.0.msi` with no change of its own, and an
  installed 1.4.0 is replaced rather than joined: the upgrade code has not moved.

## Dependencies

- **No package moved.** The only update available is still the coupled Avalonia set, **12.1.4 → 12.1.5**
  (`Avalonia`, `Avalonia.Desktop`, `Avalonia.Themes.Fluent`, `Avalonia.Fonts.Inter`). It is **held back
  as a unit**: Enigma.Avalonia.Desktop 1.3.0, still its latest release, is built against 12.1.4, and the
  set moves with it or not at all.
- `dotnet list package --outdated` reports nothing else for the four projects, and
  `--vulnerable --include-transitive` reports no known vulnerability.

## Compatibility

- **The `EBK1` container version byte is unchanged.** Every encrypted archive written by 1.0.0 through
  1.4.0 opens, verifies and restores here, and the golden 1.0.0 archive in the test suite proves it on
  every build.
- **Profiles are unchanged in both directions**: everything 1.4.0 wrote opens here, and everything this
  build writes opens in 1.4.0.
- **Archive naming, the `.sha256` sidecar format and the `.zip` format are unchanged.**
- **Windows x64** and **Linux x64**, still shipped as self-contained single-file zips that need no
  installed .NET runtime, plus the MSI for a Windows machine that has the .NET 10 runtime.

## Version

- Minor release: **1.5.0**. A user-visible change (the larger icon) and nothing already released
  breaks: the `EBK1` byte, archive naming, the sidecar format, both profile versions and the MSI's
  upgrade code are untouched.

---

# Enigma.Backup v1.4.0 Release Notes

Enigma.Backup gets the **new icon** from the set the Enigma apps now share, and a **Windows installer** you can build
from the repository in one command. The icon is the same page with a zip down its spine, without the
dark tile behind it. The installer is an MSI that puts **Enigma Backup** in Program Files, with a
shortcut on the desktop and in the program menu.

Nothing about a backup changed. The `EBK1` container version byte has not moved, profiles are written
exactly as 1.3.0 wrote them, and the real 1.0.0 archive checked into the test suite is still verified
and restored byte-for-byte on every build.

## What is new

- **The new app icon.** The window, the taskbar, the executable, the About dialog, the `app.ico` beside
  the executable and the Linux launcher entry all show the new icon: the same page and zip, now on a
  transparent background instead of a dark tile, so it sits on any taskbar or launcher colour.
- **A Windows installer.** `packaging\windows\buildmsi.ps1` (or `buildmsi.bat` from cmd) builds
  `artifacts\Enigma.Backup.X.Y.Z.msi` in one step: it cleans the repository with `git clean -dxf`,
  publishes the app with `packaging\windows\publish.ps1`, and packages the result with Enigma.Msi. The
  MSI installs **Enigma Backup** for all users in `%ProgramFiles%\Enigma Backup`, with a shortcut on the
  desktop and one in the program menu, and the icon in *Apps & features*. A later MSI replaces an earlier
  one instead of installing beside it: every MSI carries the same upgrade code. The installed app runs on
  an installed .NET 10 runtime. Building it needs Windows, the .NET 10 SDK and the WiX CLI
  (`dotnet tool install --global wix`); a copy of Enigma.Msi's worker is in
  `packaging\windows\Enigma.Msi.Worker\`.

## Files

- **Nothing new is stored, and nothing stored changed.** Profiles are written exactly as 1.3.0 wrote
  them (`formatVersion` 1 unless a pattern input or Zip asks for 2), and `settings.json` still holds the
  theme and nothing else.
- **The release zips are unchanged in shape**: the executable and `app.ico`, which is now the new icon.
- **The MSI writes nothing of its own** beyond the install folder, the two shortcuts and its Windows
  Installer registration. Your profiles and preferences stay in the per-user config folder, where an
  uninstall leaves them.

## Dependencies

- **No package moved.** The only update available is the coupled Avalonia set, **12.1.4 → 12.1.5**
  (`Avalonia`, `Avalonia.Desktop`, `Avalonia.Themes.Fluent`, `Avalonia.Fonts.Inter`). It is **held back
  as a unit**: Enigma.Avalonia.Desktop 1.3.0, still its latest release, is built against 12.1.4, and the
  set moves with it or not at all.
- `dotnet list package --outdated` reports nothing else for the four projects, and
  `--vulnerable --include-transitive` reports no known vulnerability.
- **Build-time only, not in the app:** the Windows installer is built with Enigma.Msi 1.7.0's worker
  (WixSharp_wix4 2.14.2, MIT; WiX Toolset 4.0.1 assemblies, MS-RL), committed under
  `packaging/windows/Enigma.Msi.Worker/`, and the WiX CLI the build machine installs.

## Compatibility

- **The `EBK1` container version byte is unchanged.** Every encrypted archive written by 1.0.0 through
  1.3.0 opens, verifies and restores here, and the golden 1.0.0 archive in the test suite proves it on
  every build.
- **Profiles are unchanged in both directions**: everything 1.3.0 wrote opens here, and everything this
  build writes opens in 1.3.0.
- **Archive naming, the `.sha256` sidecar format and the `.zip` format are unchanged.**
- **Windows x64** and **Linux x64**, still shipped as self-contained single-file zips that need no
  installed .NET runtime. The MSI is the Windows alternative for a machine that has the .NET 10 runtime;
  it is a 32-bit package, so on 64-bit Windows its folder is under `Program Files (x86)`, like the other
  Enigma apps.

## Version

- Minor release: **1.4.0**. User-visible additions (the new icon, a Windows installer) and nothing
  already released breaks: the `EBK1` byte, archive naming, the sidecar format and both profile versions
  are untouched.

---

# Enigma.Backup v1.3.0 Release Notes

Enigma.Backup joins the baseline every Enigma app now shares. It wears its **final icon**, opens the
**same About dialog** as its siblings, and no longer just disappears when something goes wrong that
nobody saw coming — it says so in a **Something went wrong** dialog and keeps running. Around the app,
the icon is now written **beside the executable** for shortcuts to point at, Linux gets a per-user
**install and uninstall** pair, and both platforms get the plain **publish scripts** every Enigma app
has.

Nothing about a backup changed. The `EBK1` container version byte has not moved, profiles are written
exactly as 1.2.0 wrote them, and the real 1.0.0 archive checked into the test suite is still verified
and restored byte-for-byte on every build — now on top of Enigma.Core 2.0.0.

## What is new

- **The final app icon.** The placeholder art is gone: the window, the taskbar, the executable and the
  About dialog all show the new icon — a page with a zip down its spine.
- **About is a dialog of its own, and the same one every Enigma app shows.** The ⓘ beside the settings
  gear opens it: the icon, `Enigma.Backup`, the version, the build it was cut from (selectable, for a
  bug report) and the copyright — the layout, sizes and colours of Enigma.GitClient's About, element
  for element. **Settings** now holds just the two things that are settings: the theme and the storage
  folder. The project-page link that sat in the old About section is gone with it.
- **A safety net for the unexpected.** An error the app did not see coming used to end it on the spot.
  Now it is logged and shown in a **Something went wrong** dialog that says the app is still running,
  with the message up front and the type, message and stack behind a *Details* expander and a
  **Copy details** button. Errors that keep coming are counted into the dialog already open ("2 more
  errors occurred.") instead of stacking up; the same error again within a minute is only logged; a
  cancellation you asked for is never an error. The dialog waits its turn: an error during a question
  — a password, a restore conflict — appears once that question is answered, never in its place.
- **A failed start says so.** If the app fails while it is still starting, the same dialog appears in a
  small window of its own, and closing it ends the app — rather than nothing appearing at all.
- **`app.ico` beside the executable.** The build output, every publish and the release zips carry the
  app's icon as a file next to the executable, so a shortcut or a launcher can point at it.
- **Linux: into your application launcher.** `packaging/linux/install.sh` builds the app — or takes a
  folder you already published, with `--from` — and installs it for you alone: no root, nothing outside
  your home directory, a launcher entry with the icon at eight sizes, and an `enigma-backup` command.
  Run it again to upgrade in place; `uninstall.sh` removes exactly what it wrote. Neither ever touches
  `~/.config/Enigma.Backup` or a backup you made.
- **A plain publish on both platforms.** `packaging/windows/publish.ps1` (or `publish.bat` from cmd) and
  `packaging/linux/publish.sh` run a Release, ReadyToRun publish for `win-x64` / `linux-x64` from any
  directory. The release zips are still built by the scripts at the repository root.

## Files

- **Nothing new is stored, and nothing stored changed.** Profiles are written exactly as 1.2.0 wrote
  them — `formatVersion` 1 unless a pattern input or Zip asks for 2 — and `settings.json` still holds
  the theme and nothing else.
- **The release zip holds two files now**: the executable and `app.ico`.
- **Errors are logged, not filed.** The safety net writes through the app's existing console and debug
  logging; there is still no log file, and nothing is sent anywhere. **Copy details** is how an error
  reaches a bug report.

## Dependencies

Every package is on its latest stable release:

- **Enigma.Core 1.1.0 → 2.0.0** — a major release of the library under the `EBK1` container. Its breaking
  changes are confined to the RSA and X.509 API, which Enigma.Backup never calls; AES-256-GCM and
  Argon2id are untouched, and the golden 1.0.0 archive in the test suite proves it on every build.
  BouncyCastle.Cryptography stays at **2.7.0**.
- **The coupled Avalonia set 12.1.1 → 12.1.4** — `Avalonia`, `Avalonia.Desktop`,
  `Avalonia.Themes.Fluent` and `Avalonia.Fonts.Inter` — moved as a unit with **Enigma.Avalonia.Desktop
  1.0.0 → 1.3.0**, which is built against 12.1.4 and backward compatible with 1.0.0 (new theme keys and
  options only). `AvaloniaUI.DiagnosticsSupport` stays at 2.2.3, its latest.
- **Microsoft.Extensions** (Hosting, DependencyInjection, DependencyInjection.Abstractions,
  FileSystemGlobbing, Logging.Abstractions) **10.0.10 → 10.0.14**.
- **xunit.v3 3.2.2 → 4.0.2** (tests only).
- Unchanged, already the latest: CommunityToolkit.Mvvm 8.4.2, ZstdSharp.Port 0.8.8, Enigma.Icons /
  Enigma.Icons.Phosphor / Enigma.Icons.Avalonia 1.0.0.
- `dotnet list package --outdated` reports no update available for any of the four projects, and
  `--vulnerable --include-transitive` reports no known vulnerability.

## Compatibility

- **The `EBK1` container version byte is unchanged.** Every encrypted archive written by 1.0.0 through
  1.2.0 opens, verifies and restores here. A real 1.0.0 archive is checked into the test suite and is
  verified and restored byte-for-byte on every build — the check that matters most with Enigma.Core
  moving a major version underneath.
- **Profiles are unchanged in both directions**: everything 1.2.0 wrote opens here, and everything this
  build writes opens in 1.2.0. The `formatVersion` 1 / 2 rule from 1.2.0 holds as it was.
- **Archive naming, the `.sha256` sidecar format and the `.zip` format are unchanged.**
- **Removed:** the project-page link in Settings — the uniform About dialog carries no link.
- **Windows x64** and **Linux x64**, still shipped as self-contained single-file zips that need no
  installed .NET runtime.

## Version

- Minor release: **1.3.0**. User-visible functionality is added — the About dialog, the safety net,
  the icon file, the Linux installer and the publish scripts — and nothing already released breaks: the
  `EBK1` byte, archive naming, the sidecar format and both profile versions are untouched. A major
  version of a *dependency* is not a break of this app's own contract, and the golden archive is the
  evidence that it did not become one.

---

# Enigma.Backup v1.2.0 Release Notes

Two additions to what a backup can *be*, and two corrections to where the app keeps things. An input
can now be a **rule** rather than a place — a folder plus a glob, worked out again on every run — and
an archive can now be a plain **`.zip`**, the file any file manager opens without this application.
**Restore…** and **Verify…** moved to the top bar, where they belong, and **Settings** learned to open
the folder it writes to and to say which build you are running.

The engine underneath is the one you already have: the `EBK1` container version byte has not moved,
and the real 1.0.0 archive checked into the test suite is still verified and restored byte-for-byte on
every build.

## What is new

- **Pattern inputs — a backup input can be a rule.** **`Add pattern…`** joins `Add files…` and
  `Add folder…`: pick the folder the rule applies to, type the glob, and the row reads
  `folder ▸ pattern`. It is re-resolved on **every** run, so files that appear after you saved the
  profile are picked up rather than missed. `*` matches inside one folder level and `**` at any depth —
  the same language, and the same platform case sensitivity, as the exclude field. One deliberate
  extension in the include direction: **a pattern that matches a folder's name takes that folder with
  everything in it**, which is what `DirPrefix*` is asking for and what strict file-glob semantics would
  silently answer with nothing. Excludes still win over a match, and a pattern that matches nothing is
  reported as a **warning** in the *Last run* panel — the base folder is recorded in the archive anyway,
  so it says where it looked. Silence would leave "my backup is smaller than I thought" as the only
  symptom.
- **A plain `.zip` archive format.** A third entry in *Archive options → Compression* — *"Zip (.zip) —
  Opens anywhere without this app. Cannot be encrypted, and keeps no Unix modes."* It is written in the
  same single pass as the tar formats, with the same `.sha256` sidecar beside it, and **Restore…** and
  **Verify…** open it in-app exactly as they open the others. So does every unzip tool.
- **A zip is never encrypted, and the app says so rather than pretending.** Choosing Zip clears the
  *Encrypt with a password* toggle and disables it, with the reason on the card; a hand-edited profile
  asking for both is refused with a clear message before a single byte is written. The BCL offers no zip
  encryption at all, ZipCrypto is broken, and WinZip-AES would not open in Explorer — every alternative
  either defeats the point of choosing zip or offers something that merely looks like protection. If you
  want encryption, choose Zstandard or Gzip.
- **Restore… and Verify… are in the top bar now**, beside the settings gear, and the bottom bar is the
  accent **Back up** alone. Neither command ever read anything from the form — both are "pick an
  archive, go" — but sitting beside **Back up** they read as its peers, which was exactly wrong. Nothing
  about what they do changed.
- **Settings names the folder it writes to, and opens it.** A **Storage** card carries the
  `%APPDATA%\Enigma.Backup` / `~/.config/Enigma.Backup` path — the folder holding both `settings.json`
  and `profiles/` — with an **Open folder** button that shows it in your file manager, creating it first
  if nothing has been written there yet.
- **Settings says which version you are running.** An **About** section below the cards: the app icon,
  the name, `Version 1.2.0`, the copyright line, and a link to the project page.

## Files

- **A profile is written as the lowest format version that can express it.** A profile carrying at
  least one **pattern input**, or **`Compression: Zip`**, is stamped `formatVersion` **2**. Every other
  profile is still written as `formatVersion` **1**, byte-for-byte as 1.1.0 wrote it. Both are read
  here; what a profile *says* is always what it *is*.
- **A zip run writes the same pair of files as any other run** —
  `<Profile>_yyyy-MM-dd_HHmmss.zip` and `<Profile>_yyyy-MM-dd_HHmmss.zip.sha256` — in the output
  folder, with the naming and the `sha256sum` sidecar format unchanged.
- **Nothing new is stored.** The Storage card and the About section only read what is already there;
  `settings.json` still holds the theme and nothing else.

## Dependencies

- **Nothing was added and nothing moved.** Zip comes from the BCL's `System.IO.Compression`, so a third
  archive format costs no package at all.
- The set is unchanged: Avalonia 12.1.1 with its coupled Fluent/Inter/DiagnosticsSupport set and
  Enigma.Avalonia.Desktop 1.0.0, the three Enigma.Icons packages at 1.0.0, Enigma.Core 1.1.0,
  ZstdSharp.Port 0.8.8, the Microsoft.Extensions packages at 10.0.10, CommunityToolkit.Mvvm 8.4.2 and
  xunit.v3 3.2.2.
- `dotnet list package --outdated` reports no update available for any of the four projects, and
  `--vulnerable --include-transitive` reports no known vulnerability.

## Compatibility

- **The `EBK1` container version byte is unchanged.** Every encrypted archive written by 1.0.0, 1.0.1
  or 1.1.0 opens, verifies and restores here. This is not an assurance: a real 1.0.0 archive is checked
  into the test suite and is verified and restored byte-for-byte on every build.
- **Archive naming and the `.sha256` sidecar format are unchanged**, and the unencrypted `.tar.zst` /
  `.tar.gz` archives are still ordinary tar files any standard tool unpacks.
- **A profile that uses nothing new is still `formatVersion` 1**, and remains readable by 1.0.x and
  1.1.0 exactly as 1.1.0 promised. A test pins that rule, because it is what the promise stands on.
- **A profile that uses a pattern input or Zip is `formatVersion` 2, and 1.0.x / 1.1.0 refuse it — by
  design.** They stop with their existing "different format version" message instead of reading it as
  less than it says. This is forward incompatibility, chosen deliberately: an older build quietly
  backing up fewer files than the profile asks for is the failure a backup tool must not have. Nothing
  already in your hands breaks — an older build simply declines a profile that asks for something it
  does not have.
- **`.zip` archives open in any stock tool** — Explorer, Finder, `unzip`, 7-Zip. They use Deflate with
  trailing data descriptors (the consequence of writing in one pass), no Zip64 and no encryption.
- **What a zip does not carry.** Timestamps are DOS dates: two-second resolution, and a hard
  1980–2107 range that an out-of-range modification time is **clamped** into rather than failing the run
  over. Unix permission bits are not representable in the format and are not written, so an executable
  restored from a zip needs its bit set again. Tar keeps both. This is the price of a file that anything
  can open, and it is stated on the format's own row in the drop-down rather than left to be discovered.
- **Restore and verify behave as before**, including the per-conflict Skip / Overwrite / Abort choice
  and the Skip / Retry / Abort error policy with *apply to all* — the zip restore runs through the same
  path-traversal rejection, the same conflict question and the same progress as the tar one.
- **Windows x64** and **Linux x64**, still shipped as self-contained single-file zips that need no
  installed .NET runtime.

## Version

- Minor release: **1.2.0**. User-visible functionality is added — pattern inputs, a third archive
  format, the relocated commands and the Settings additions — and nothing already released breaks: the
  `EBK1` byte, archive naming, the sidecar format and version-1 profiles are all untouched, so every
  archive and every feature-free profile still works. A patch would misdescribe two new capabilities;
  a major would claim a compatibility break that did not happen. An older build declining a profile that
  asks for a feature it does not have is forward incompatibility — stated above rather than hidden, and
  exactly what a minor is for.

---

# Enigma.Backup v1.1.0 Release Notes

The app is redrawn. Enigma.Backup is now built on **Enigma.Avalonia.Desktop**, the house control
library — its Fluent theme, its in-window dialogs, its overlay and its notification bar — and it has
a preference of its own for the first time: the theme. Nothing about a backup changed. The pipeline,
the container, the profile format and the file names are the same, so an archive written by any 1.0.x
build opens here exactly as it did.

## What is new

- **A theme preference — `System`, `Light` or `Dark`.** The gear at the end of the profile bar opens
  **Settings**; the choice repaints the app the moment you make it and is remembered afterwards. The
  default is `System`, which follows the desktop rather than pinning a variant — and it is a value you
  can return to, not just the state before your first click.
- **Dialogs open in the window, not beside it.** Every question the app asks — the password, a profile
  name, a confirmation, the Skip / Retry / Abort decision, a restore conflict — is now raised inside
  the main window over a dimmed background instead of as a separate window. Enter and Escape work as
  they did, and dismissing a decision still aborts rather than silently skipping.
- **A run reports itself on a card.** Backup, restore and verify each raise a card over the window
  carrying the phase, the current file, the percentage and **Cancel**. The status bar and progress bar
  at the bottom of the window are gone; the action row is just the three buttons now.
- **The outcome arrives as a banner.** When a run ends, a bar at the top of the window says how it
  went — success, something left out, or a failure — and the **Last run** panel still holds the full
  detail: the archive path, the sizes, the durations and the per-file skipped and warning lists.
- **The window itself is restyled.** The output folder and the exclude-glob field are typed editors
  with their action buttons inline, compression and encryption are grouped as setting cards under
  *Archive options*, and every command and section heading carries a Phosphor icon.

## Files

- **New: `settings.json`**, beside the `profiles/` folder that already exists —
  `%APPDATA%\Enigma.Backup\settings.json` on Windows, `~/.config/Enigma.Backup/settings.json` on
  Linux. It holds the theme preference and nothing else. It is written the first time you change one,
  so **its absence is normal**; deleting it simply returns the app to following the system, and a file
  that has been hand-edited into something unreadable is logged and ignored rather than being allowed
  to stop the app from opening.
- Profiles are untouched, in the same folder and the same format as before.

## Dependencies

Four packages are added, all at 1.0.0, all in the Avalonia-coupled group:

- **Enigma.Avalonia.Desktop** — the control library: its Fluent theme, the `ContentDialog` / `Overlay`
  / `InfoBar` hosts, the file and folder picker services, the `SettingsCard` family and the typed
  editors.
- **Enigma.Icons**, **Enigma.Icons.Phosphor**, **Enigma.Icons.Avalonia** — the icon set used across
  the restyled window and the dialog headers. The glyphs are [Phosphor
  Icons](https://phosphoricons.com/), MIT-licensed upstream.
- **Size.** Together these add about **4.1 MB** of assemblies to the published build, nearly all of it
  `Enigma.Icons.Phosphor.dll` (4.0 MB — the whole glyph set). The zips grow accordingly; for
  reference, 1.0.1's were 45 MB (linux-x64) and 47 MB (win-x64).
- Enigma.Avalonia.Desktop depends on **Enigma.Core 1.0.0**, which loses to the **1.1.0** this solution
  already pins — so the cryptography under an archive is the same build 1.0.1 shipped, and
  `GoldenArchiveCompatibilityTests` is what proves that resolution held.
- Nothing else moved. Avalonia stays at 12.1.1 with its coupled Fluent/Inter/DiagnosticsSupport set,
  ZstdSharp.Port at 0.8.8, the Microsoft.Extensions packages at 10.0.10, CommunityToolkit.Mvvm at
  8.4.2 and xunit.v3 at 3.2.2. `dotnet list package --outdated` reports no update available for any
  project, and `--vulnerable --include-transitive` reports no known vulnerability.

## Compatibility

- **The engine did not change at all.** `Enigma.Backup.Core` — scanning, tar, compression, the `EBK1`
  container, restore and verification — is byte-for-byte identical to the 1.0.1 tag. This release is
  the app around it.
- **The `EBK1` container version byte is unchanged.** Every encrypted archive written by 1.0.0 or
  1.0.1 opens, verifies and restores here, and the 1.0.0 archive checked into the test suite is
  verified and restored byte-for-byte on every build.
- **Profile JSON is unchanged** — same `formatVersion`, same fields, same folder. A profile written by
  1.0.x loads unchanged, and one written here is still readable by 1.0.x.
- **Archive naming and the `.sha256` sidecar format are unchanged**, as are the unencrypted
  `.tar.zst` / `.tar.gz` archives, which remain ordinary tar files any standard tool can unpack.
- **Restore and verify behave as before**, including the per-conflict Skip / Overwrite / Abort choice
  and the Skip / Retry / Abort error policy with *apply to all*.
- The only new file on disk is `settings.json`, and it is additive: 1.0.x ignores it, and this release
  works without it.
- **Windows x64** and **Linux x64**, still shipped as self-contained single-file zips that need no
  installed .NET runtime.

## Version

- Minor release: **1.1.0**. User-visible functionality is added — a theme preference, in-window
  dialogs, the run card and the outcome banner — and nothing breaks: no format, no file name and no
  stored data changed, so every 1.0.x archive and profile still works. A patch would misdescribe a
  redrawn app; a major would claim a compatibility break that did not happen.

---

# Enigma.Backup v1.0.1 Release Notes

A maintenance release. It moves the cryptography dependency forward and adds the regression guard
that makes moving it forward safe to do again. There is no change to the application, to the archive
format, or to anything you interact with — an archive written by 1.0.0 is opened by 1.0.1 exactly as
it always was.

## Dependencies

- **Enigma.Core 1.0.0 → 1.1.0** — the package providing Argon2id and AES-256-GCM. It is a
  dependency-only release upstream: its public API is unchanged, and the change it carries is the one
  below.
- **BouncyCastle.Cryptography 2.6.2 → 2.7.0**, transitively — the primitives sitting directly under
  every encrypted archive.
- Every other package was current at release time and is unchanged: Avalonia 12.1.1 (and its coupled
  Fluent/Inter/DiagnosticsSupport set), ZstdSharp.Port 0.8.8, the Microsoft.Extensions 10.0.10
  packages, CommunityToolkit.Mvvm 8.4.2 and xunit.v3 3.2.2. No dependency reports a known
  vulnerability.

## Compatibility

- **The `EBK1` container version byte is unchanged**, and archives written by 1.0.0 stay readable.
- This is no longer only an assurance. A real 1.0.0 archive — produced by the actual backup pipeline,
  at the shipped Argon2id parameters — is checked into the test suite, and the build verifies it
  against its sidecar and restores it byte-for-byte on every run. A change in Argon2id or AES-256-GCM
  arriving through a future dependency bump fails the build instead of quietly making people's
  backups unopenable, which is a class of failure no round-trip test can detect: a round trip
  encrypts and decrypts with the same code, so it agrees with itself whatever it does.
- Encryption throughput is unchanged, measured directly against 1.0.0 on the same machine.
- Profiles, output filenames, the sidecar format and the unencrypted `.tar.zst` / `.tar.gz` archives
  are all untouched.

## Version

- Maintenance release: **1.0.1**. No API change, no behaviour change and no format change, so this is
  a patch — even though the dependency it carries numbered the same change a minor for itself.

---

# Enigma.Backup v1.0.0 Release Notes

The first release of **Enigma.Backup** — a cross-platform desktop app that packs selected files and
folders into a single compressed, optionally encrypted archive, and restores and verifies it again.
The whole product is one streaming pipeline, `scan → tar → compress → [encrypt] → file`, run in a
single pass with no temporary files, so a backup's size is bounded by the disk rather than by memory.
Everything the user is asked during a run — a password, an unreadable file, a restore conflict —
enters the engine through an interface, which is what keeps the core library free of any UI.

## Feature overview

- **Profiles** — a named set of input paths, output folder, compression choice, encryption flag and
  exclude globs, stored as one JSON file per profile in the per-user config folder. Save, Save as,
  Rename, Delete, plus Import/Export to arbitrary locations for moving a profile between machines.
- **Input scanning** — files and folders in any mix, canonicalized and deduplicated so overlapping
  inputs are merged rather than archived twice; the output folder is always excluded from its own
  backup; glob exclusion patterns (`**/bin/**`, `*.log`) are applied during the scan; hidden files
  are included and directory symlinks are recorded as warnings rather than followed.
- **Archives** — one timestamped output per run, `<Profile>_yyyy-MM-dd_HHmmss.tar.zst` or `.tar.gz`,
  written beside a `.sha256` sidecar in `sha256sum` format that is computed on the output bytes as
  they are written. Unencrypted archives are ordinary tar files, restorable with standard tools.
- **Encryption** — optional AES-256-GCM in chunked segments (the `EBK1` container), with the key
  derived by Argon2id at 64 MiB / 3 iterations / parallelism 4 and the parameters and salt recorded
  in the file header. The password is a parameter, prompted per run and never stored, logged or
  cached. Wrong passwords, tampering and truncation are all detected and reported distinctly.
- **Restore and verify** — restore streams an archive back to a destination with a per-conflict
  Skip / Overwrite / Abort choice; verify re-reads an archive against its sidecar and, when
  encrypted, authenticates every GCM tag.
- **Failure handling** — an unreadable or missing entry raises Skip / Retry / Abort with an
  *apply to all further errors* option; everything skipped is listed in the end-of-run summary.
  Abort and Cancel both delete the partial archive, so no half-written backup survives a run.
- **Cross-cutting** — every long operation reports live progress (current file, bytes, overall
  percentage), is cancellable, and cannot take the window down: a cancellation, an abort and an
  outright failure each end as a summary rather than an exception.

## Compatibility

- **Windows x64** and **Linux x64**, shipped as self-contained single-file zips that need no
  installed .NET runtime.
- Built on **.NET 10** with **Avalonia 12.1.1**; the core library targets `net10.0` because the
  archive pipeline is built on `System.Formats.Tar`.
- Encryption is provided by **Enigma.Core 1.0.0** (Argon2id + AES-256-GCM), compression by
  **ZstdSharp.Port 0.8.8** and the BCL's `GZipStream`.
- The `EBK1` container is at version 1. Field details may be refined within version 1; any change
  after this release bumps the version byte, so archives written by 1.0.0 stay readable.

## Version

- Initial release: **1.0.0**.
