# Roadmap

| ID               | Title                                        | Status      | Plan                          |
|------------------|----------------------------------------------|-------------|-------------------------------|
| FEATURE-3E11     | Enigma.Backup v1 — cross-platform backup app | DONE        | docs/plan/FEATURE-3E11.md     |
| - PHASE01        | Repo & solution scaffolding                  | DONE        | (in FEATURE-3E11.md)          |
| - PHASE02        | Core: profiles & input scanning              | DONE        | (in FEATURE-3E11.md)          |
| - PHASE03        | Core: tar + compression pipeline & verify    | DONE        | (in FEATURE-3E11.md)          |
| - PHASE04        | Core: encryption container (Enigma.Core)     | DONE        | (in FEATURE-3E11.md)          |
| - PHASE05        | Avalonia desktop app                         | DONE        | (in FEATURE-3E11.md)          |
| - PHASE06        | Release readiness                            | DONE        | (in FEATURE-3E11.md)          |
| FEATURE-3A2D     | Enigma.Core 1.1.0 upgrade & 1.0.1 release    | DONE        | docs/plan/FEATURE-3A2D.md     |
| FEATURE-17FE     | Enigma.Avalonia.Desktop adoption & 1.1.0     | DONE        | docs/plan/FEATURE-17FE.md     |
| - PHASE01        | Package, theme & icon foundation             | DONE        | (in FEATURE-17FE.md)          |
| - PHASE02        | Dialogs & pickers on the library services    | DONE        | (in FEATURE-17FE.md)          |
| - PHASE03        | Main-window restyle                          | DONE        | (in FEATURE-17FE.md)          |
| - PHASE04        | Theme preference & Settings dialog           | DONE        | (in FEATURE-17FE.md)          |
| - PHASE05        | Release readiness: 1.1.0                     | DONE        | (in FEATURE-17FE.md)          |
| FEATURE-7F99     | Pattern inputs, zip format & 1.2.0           | DONE        | docs/plan/FEATURE-7F99.md     |
| - PHASE01        | Pattern inputs                               | DONE        | (in FEATURE-7F99.md)          |
| - PHASE02        | Zip archive format                           | DONE        | (in FEATURE-7F99.md)          |
| - PHASE03        | Restore & Verify relocation                  | DONE        | (in FEATURE-7F99.md)          |
| - PHASE04        | Settings folder & About                      | DONE        | (in FEATURE-7F99.md)          |
| - PHASE05        | Release readiness: 1.2.0                     | DONE        | (in FEATURE-7F99.md)          |
| FEATURE-0725     | Update NuGet packages to latest              | DONE        | docs/plan/FEATURE-0725.md     |
| FEATURE-9755     | New app icons                                | DONE        | docs/plan/FEATURE-9755.md     |
| FEATURE-4573     | Uniform About dialog                         | DONE        | docs/plan/FEATURE-4573.md     |
| FEATURE-5D75     | App icon in the output directory             | DONE        | docs/plan/FEATURE-5D75.md     |
| FEATURE-AD48     | Catch unhandled exceptions                   | DONE        | docs/plan/FEATURE-AD48.md     |
| - PHASE01        | Hooks, policy and logging                    | DONE        | (in FEATURE-AD48.md)          |
| - PHASE02        | The error dialog                             | DONE        | (in FEATURE-AD48.md)          |
| - PHASE03        | Startup failure window                       | DONE        | (in FEATURE-AD48.md)          |
| FEATURE-61C4     | Linux install and uninstall scripts          | DONE        | docs/plan/FEATURE-61C4.md     |
| FEATURE-251A     | Publish scripts for Windows and Linux        | DONE        | docs/plan/FEATURE-251A.md     |
| FEATURE-93D8     | Release 1.3.0                                | DONE        | docs/plan/FEATURE-93D8.md     |
| FEATURE-F207     | New icon set without the tile                | DONE        | docs/plan/FEATURE-F207.md     |
| FEATURE-A834     | Windows MSI build script                     | DONE        | docs/plan/FEATURE-A834.md     |
| - PHASE01        | Vendor the Enigma.Msi worker CLI             | DONE        | (in FEATURE-A834.md)          |
| - PHASE02        | The buildmsi scripts                         | DONE        | (in FEATURE-A834.md)          |
| FEATURE-9663     | Release 1.4.0                                | DONE        | docs/plan/FEATURE-9663.md     |
| FEATURE-76FB     | Icon set final3                              | DONE        | docs/plan/FEATURE-76FB.md     |
| FEATURE-63DB     | Release 1.5.0                                | DONE        | docs/plan/FEATURE-63DB.md     |
| FEATURE-95BE     | Navigation rail and page-based UI            | DONE        | docs/plan/FEATURE-95BE.md     |
| - PHASE01        | Runs in a content dialog                     | DONE        | (in FEATURE-95BE.md)          |
| - PHASE02        | Rail and Verify & Restore page               | DONE        | (in FEATURE-95BE.md)          |
| - PHASE03        | Settings page                                | DONE        | (in FEATURE-95BE.md)          |
| - PHASE04        | Profiles page and single backup              | DONE        | (in FEATURE-95BE.md)          |
| - PHASE05        | Backup with a profile                        | DONE        | (in FEATURE-95BE.md)          |
| FEATURE-464A     | Centre the page content                      | DONE        | docs/plan/FEATURE-464A.md     |
| FEATURE-3310     | About dialog shows Enigma Backup             | DONE        | docs/plan/FEATURE-3310.md     |
| FEATURE-63B5     | Release 1.6.0                                | DONE        | docs/plan/FEATURE-63B5.md     |
| FEATURE-1AA8     | Enigma Backup in every user-facing text      | DONE        | docs/plan/FEATURE-1AA8.md     |
| - PHASE01        | Core error messages                          | DONE        | (in FEATURE-1AA8.md)          |
| - PHASE02        | The Windows exe's metadata                   | DONE        | (in FEATURE-1AA8.md)          |
| - PHASE03        | Linux launcher and install scripts           | DONE        | (in FEATURE-1AA8.md)          |
| CODE-REVIEW-B8A6 | [High] Restore writes whole files only       | DONE        | docs/plan/CODE-REVIEW-B8A6.md |
| CODE-REVIEW-7262 | [High] Runs off the UI thread                | DONE        | docs/plan/CODE-REVIEW-7262.md |
| CODE-REVIEW-B78E | [Medium] One retry/abort/skip helper         | DONE        | docs/plan/CODE-REVIEW-B78E.md |
| CODE-REVIEW-5304 | [Medium] Editor factory, singleton shell     | DONE        | docs/plan/CODE-REVIEW-5304.md |
| CODE-REVIEW-1AAC | [Medium] Fewer page dependencies             | DONE        | docs/plan/CODE-REVIEW-1AAC.md |
| CODE-REVIEW-9FD2 | [Medium] Shared styles file                  | DONE        | docs/plan/CODE-REVIEW-9FD2.md |
| CODE-REVIEW-2EA7 | [Medium] Rolling log file                    | DONE        | docs/plan/CODE-REVIEW-2EA7.md |
| CODE-REVIEW-2FC3 | [Medium] Name the side that failed           | DONE        | docs/plan/CODE-REVIEW-2FC3.md |
| CODE-REVIEW-1454 | [Medium] Delete only our own archive         | DONE        | docs/plan/CODE-REVIEW-1454.md |
| CODE-REVIEW-9EBC | [Medium] Report failed best-effort steps     | DONE        | docs/plan/CODE-REVIEW-9EBC.md |
| CODE-REVIEW-9E30 | [Medium] Destination failure tests           | DONE        | docs/plan/CODE-REVIEW-9E30.md |
| CODE-REVIEW-C042 | [Medium] Test the dialog plumbing            | DONE        | docs/plan/CODE-REVIEW-C042.md |
| CODE-REVIEW-D0F9 | [Medium] Bound and cancel the KDF            | DONE        | docs/plan/CODE-REVIEW-D0F9.md |
| CODE-REVIEW-3AD8 | [Medium] Host content root and dispose       | DONE        | docs/plan/CODE-REVIEW-3AD8.md |
| CODE-REVIEW-7045 | [Medium] Verify reads the file once          | DONE        | docs/plan/CODE-REVIEW-7045.md |
| CODE-REVIEW-90D0 | [Medium] Virtualise the outcome lists        | DONE        | docs/plan/CODE-REVIEW-90D0.md |
| CODE-REVIEW-2AC8 | [Low] One path-comparison rule               | DONE        | docs/plan/CODE-REVIEW-2AC8.md |
| CODE-REVIEW-BFEB | [Low] Launcher creates the folder            | DONE        | docs/plan/CODE-REVIEW-BFEB.md |
| CODE-REVIEW-57A9 | [Low] PageHeader control                     | DONE        | docs/plan/CODE-REVIEW-57A9.md |
| CODE-REVIEW-2495 | [Low] ei:Icon in the app's markup            | DONE        | docs/plan/CODE-REVIEW-2495.md |
| CODE-REVIEW-7E9E | [Low] One monospace font resource            | DONE        | docs/plan/CODE-REVIEW-7E9E.md |
| CODE-REVIEW-BEF9 | [Low] Buttons grow with their text           | DONE        | docs/plan/CODE-REVIEW-BEF9.md |
| CODE-REVIEW-6F38 | [Low] Unused prefix in MainWindow            | DONE        | docs/plan/CODE-REVIEW-6F38.md |
| CODE-REVIEW-F89F | [Low] Log levels of profile failures         | DONE        | docs/plan/CODE-REVIEW-F89F.md |
| CODE-REVIEW-9504 | [Low] No raw exception messages shown        | DONE        | docs/plan/CODE-REVIEW-9504.md |
| CODE-REVIEW-E70E | [Low] Observe discarded HideAsync            | DONE        | docs/plan/CODE-REVIEW-E70E.md |
| CODE-REVIEW-6559 | [Low] async void handlers delegate           | DONE        | docs/plan/CODE-REVIEW-6559.md |
| CODE-REVIEW-78F2 | [Low] Async zip calls                        | DONE        | docs/plan/CODE-REVIEW-78F2.md |
| CODE-REVIEW-4E59 | [Low] Cancellation tokens in the Desktop     | DONE        | docs/plan/CODE-REVIEW-4E59.md |
| CODE-REVIEW-1FF5 | [Low] Record the *.Tests naming              | DONE        | docs/plan/CODE-REVIEW-1FF5.md |
| CODE-REVIEW-CB8C | [Low] Restored files start private           | DONE        | docs/plan/CODE-REVIEW-CB8C.md |
| CODE-REVIEW-3AFA | [Low] Size limit on small files              | DONE        | docs/plan/CODE-REVIEW-3AFA.md |
| CODE-REVIEW-80A8 | [Low] Split the two 500-line files           | DONE        | docs/plan/CODE-REVIEW-80A8.md |
| CODE-REVIEW-F936 | [Low] Remove unexplained ! operators         | DONE        | docs/plan/CODE-REVIEW-F936.md |
| CODE-REVIEW-894B | [Low] Stale root configuration lines         | DONE        | docs/plan/CODE-REVIEW-894B.md |
| CODE-REVIEW-1FF2 | [Low] Measure and trim glob matching         | DONE        | docs/plan/CODE-REVIEW-1FF2.md |
| BUG-91FE         | Progress floods the window                   | DONE        | docs/plan/BUG-91FE.md         |
| FEATURE-5C20     | Release 1.7.0                                | DONE        | docs/plan/FEATURE-5C20.md     |
| FEATURE-D02A     | Every NuGet package at its latest            | DONE        | docs/plan/FEATURE-D02A.md     |
| - PHASE01        | Avalonia 12.2.2 & Enigma libraries           | DONE        | (in FEATURE-D02A.md)          |
| - PHASE02        | Enigma.Core 3, MS Extensions 11              | DONE        | (in FEATURE-D02A.md)          |
| - PHASE03        | ZstdSharp.Port 0.9.1                         | DONE        | (in FEATURE-D02A.md)          |
| FEATURE-1AB0     | Exclude patterns behind a toggle             | DONE        | docs/plan/FEATURE-1AB0.md     |
| FEATURE-5494     | Profiles in a searchable list                | DONE        | docs/plan/FEATURE-5494.md     |
| - PHASE01        | Choose a profile in a dialog                 | DONE        | (in FEATURE-5494.md)          |
| - PHASE02        | Profiles page: list and form dialog          | DONE        | (in FEATURE-5494.md)          |
| FEATURE-A669     | Release 1.8.0                                | DONE        | docs/plan/FEATURE-A669.md     |
| CODE-REVIEW-795F | [Critical] Restore every name archived       | DONE        | docs/plan/CODE-REVIEW-795F.md |
| CODE-REVIEW-A1C6 | [High] Skip or retry a failed entry          | DONE        | docs/plan/CODE-REVIEW-A1C6.md |
| CODE-REVIEW-DFCD | [High] Cut gzip never looks complete         | DONE        | docs/plan/CODE-REVIEW-DFCD.md |
| CODE-REVIEW-CDEF | [High] Pre-1970 dates in a tar               | DONE        | docs/plan/CODE-REVIEW-CDEF.md |
| CODE-REVIEW-5A28 | [High] Archive regular files only            | DONE        | docs/plan/CODE-REVIEW-5A28.md |
| CODE-REVIEW-8488 | [High] Archive on disk before success        | DONE        | docs/plan/CODE-REVIEW-8488.md |
| CODE-REVIEW-DCBB | [High] Round trips of untidy trees           | DONE        | docs/plan/CODE-REVIEW-DCBB.md |
| CODE-REVIEW-C384 | [Medium] Ask about a mid-file read error     | DONE        | docs/plan/CODE-REVIEW-C384.md |
| CODE-REVIEW-9701 | [Medium] Padded file is not a success        | DONE        | docs/plan/CODE-REVIEW-9701.md |
| CODE-REVIEW-7DA3 | [Medium] Log what a run left out             | DONE        | docs/plan/CODE-REVIEW-7DA3.md |
| CODE-REVIEW-53DE | [Medium] Cancel test without a clock         | DONE        | docs/plan/CODE-REVIEW-53DE.md |
| CODE-REVIEW-3528 | [Medium] Runners for the pages' runs         | DONE        | docs/plan/CODE-REVIEW-3528.md |
| CODE-REVIEW-083E | [Medium] Split ProfileEditorViewModel        | DONE        | docs/plan/CODE-REVIEW-083E.md |
| CODE-REVIEW-5DA5 | [Medium] Check an archive's contents         | DONE        | docs/plan/CODE-REVIEW-5DA5.md |
| CODE-REVIEW-AACF | [Low] Archives start private                 | DONE        | docs/plan/CODE-REVIEW-AACF.md |
| CODE-REVIEW-845D | [Low] Unicode forms of a password            | DONE        | docs/plan/CODE-REVIEW-845D.md |
| CODE-REVIEW-CEEF | [Low] Injected restore file system           | DONE        | docs/plan/CODE-REVIEW-CEEF.md |
| CODE-REVIEW-1C5A | [Low] One caption text style                 | DONE        | docs/plan/CODE-REVIEW-1C5A.md |
| CODE-REVIEW-2B41 | [Low] Record the blocking bridge             | DONE        | docs/plan/CODE-REVIEW-2B41.md |
| CODE-REVIEW-87E3 | [Low] Split five long test files             | DONE        | docs/plan/CODE-REVIEW-87E3.md |
| CODE-REVIEW-A2F7 | [Low] Test project names                     | ABANDONED   | docs/plan/CODE-REVIEW-A2F7.md |
| FEATURE-F77E     | Release 1.9.0                                | DONE        | docs/plan/FEATURE-F77E.md     |
| FEATURE-C3D8     | Enigma shell window                          | IN PROGRESS | docs/plan/FEATURE-C3D8.md     |
| - PHASE01        | Enigma.Avalonia.Desktop 1.6.0                | DONE        | (in FEATURE-C3D8.md)          |
| - PHASE02        | The window on the shell                      | DONE        | (in FEATURE-C3D8.md)          |
| - PHASE03        | Title bar buttons                            | TODO        | (in FEATURE-C3D8.md)          |
| - PHASE04        | Shell settings                               | TODO        | (in FEATURE-C3D8.md)          |
| - PHASE05        | Shell section on the Settings page           | TODO        | (in FEATURE-C3D8.md)          |
| FEATURE-5C9D     | Password prompt on Enigma editors            | TODO        | docs/plan/FEATURE-5C9D.md     |
| FEATURE-2BE4     | Release 1.10.0                               | TODO        | docs/plan/FEATURE-2BE4.md     |

> `CODE-REVIEW-A2F7` abandoned — the finding (TEST-04) recommends no change: the bare `.Tests` is this repository's name on purpose, recorded in `CLAUDE.md` by `CODE-REVIEW-1FF5`.

> `CODE-REVIEW-CDEF` the finding (EXC-04) did not reproduce: .NET archives and restores dates before 1970, whatever the documentation of `TarEntry.ModificationTime` says. Tests hold that in place, and no code changed.
