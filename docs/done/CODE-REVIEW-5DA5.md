# CODE-REVIEW-5DA5 — [Medium] Check an archive's contents

**Branch:** `review/code-review-5da5-check-contents`
**Run:** review/2026-12-31-solution-review-fixes

## Summary

**Verify** compared a digest and, for an encrypted archive, authenticated its blocks. It never looked inside, so an
archive that matched its checksum and could not be restored passed. It now also reads the contents to the end, with
the code a restore uses (`ArchiveReader`), and writes nothing. Without a checksum file it does so too, and says what
that proves: everything for an encrypted archive, whose blocks authenticate themselves, and not everything for a
plain one.

Two more things follow from it. A restore of an unencrypted archive that no longer matches its checksum file asks
first. And a setting, off by default, reads every archive back as soon as it is written. A Zstandard archive now
also carries the format's own checksum, so damage shows without the checksum file.

## Files/modules touched

- Created:
  - `docs/done/CODE-REVIEW-5DA5.md`
  - `src/Enigma.Backup.Core/Archiving/ArchiveReader.cs`
  - `src/Enigma.Backup.Core/Archiving/ArchivedEntry.cs`
  - `src/Enigma.Backup.Core/Archiving/IArchiveVisitor.cs`
  - `src/Enigma.Backup.Core/Verification/ChecksumState.cs`
  - `src/Enigma.Backup.Core/Verification/ContentsCheck.cs`
  - `src/Enigma.Backup.Core/Verification/ContentsReading.cs`
  - `src/Enigma.Backup.Core/Verification/Verdict.cs`
  - `src/Enigma.Backup.Desktop/Services/BackupCheck.cs`
  - `tests/Enigma.Backup.Core.Tests/Verification/ContentsCheckTests.cs`
  - `tests/Enigma.Backup.Desktop.Tests/Services/BackupCheckTests.cs`
- Modified:
  - `CLAUDE.md`
  - `README.md`
  - `docs/QA-CHECKLIST.md`
  - `docs/plan/CODE-REVIEW-5DA5.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Core/Archiving/CompressionStreams.cs`
  - `src/Enigma.Backup.Core/Restoring/EntryRestorer.cs`
  - `src/Enigma.Backup.Core/Restoring/RestoreService.cs`
  - `src/Enigma.Backup.Core/Verification/IVerificationService.cs`
  - `src/Enigma.Backup.Core/Verification/VerificationOutcome.cs`
  - `src/Enigma.Backup.Core/Verification/VerificationProgress.cs`
  - `src/Enigma.Backup.Core/Verification/VerificationResult.cs`
  - `src/Enigma.Backup.Core/Verification/VerificationService.cs`
  - `src/Enigma.Backup.Desktop/Hosting/ServiceCollectionExtensions.cs`
  - `src/Enigma.Backup.Desktop/Services/BackupRunner.cs`
  - `src/Enigma.Backup.Desktop/Services/RestoreRunner.cs`
  - `src/Enigma.Backup.Desktop/Services/VerificationRunner.cs`
  - `src/Enigma.Backup.Desktop/Settings/AppSettings.cs`
  - `src/Enigma.Backup.Desktop/Settings/AppSettingsStore.cs`
  - `src/Enigma.Backup.Desktop/Settings/IAppSettingsStore.cs`
  - `src/Enigma.Backup.Desktop/ViewModels/RunSummary.cs`
  - `src/Enigma.Backup.Desktop/ViewModels/RunViewModel.cs`
  - `src/Enigma.Backup.Desktop/ViewModels/SettingsPageViewModel.cs`
  - `src/Enigma.Backup.Desktop/Views/Pages/SettingsPage.axaml`
  - `tests/Enigma.Backup.Core.Tests/Encryption/Ebk1ContainerTests.cs`
  - `tests/Enigma.Backup.Core.Tests/Verification/VerificationServiceTests.cs`
  - `tests/Enigma.Backup.Desktop.Tests/Settings/AppSettingsStoreTests.cs`
  - `tests/Enigma.Backup.Desktop.Tests/TestSupport/FakeAppSettingsStore.cs`
  - `tests/Enigma.Backup.Desktop.Tests/TestSupport/FakeRunServices.cs`
  - `tests/Enigma.Backup.Desktop.Tests/TestSupport/Harness.cs`
  - `tests/Enigma.Backup.Desktop.Tests/TestSupport/Results.cs`
  - `tests/Enigma.Backup.Desktop.Tests/ViewModels/RunSummaryTests.cs`
  - `tests/Enigma.Backup.Desktop.Tests/ViewModels/SettingsPageViewModelTests.cs`
  - `tests/Enigma.Backup.Desktop.Tests/ViewModels/VerifyRestorePageViewModelTests.cs`
- Deleted:
  - `src/Enigma.Backup.Core/Restoring/ArchivedEntry.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Should a restore compare the digest of an encrypted archive too? | No | Each block proves itself before it is written, so a second read of the whole file would prove nothing more |
| What does a check say about an encrypted archive that authenticates while its checksum differs? | A mismatch, and that the checksum file may be what is wrong | Its blocks cannot all authenticate and be damaged |
| What do left-out entries make of a check? | A warning, `ContentsIncomplete`, with the same list a restore ends with | The archive is sound, but a restore of it is not complete |
| When does the check after a backup fail the run? | When the archive does not pass. A check that was cancelled or could not be made leaves an amber outcome | The archive is finished and stays; nothing may say that it was deleted |
| A setting that could not be written to disk? | It now lasts until the app closes | The check reads the store at each backup, so a choice that failed to save would otherwise do nothing |

## Deviations & follow-ups

- A zip is read twice, once for its digest and once for its contents, because it is read by seeking. Its progress counts both.
- `NeedsPasswordAsync` no longer depends on the checksum file, so an encrypted archive always asks for its password.
- The Desktop asks for the password before a restore starts instead of after a first attempt was refused. `RestoreRunner` lost its loop.
- `VerificationOutcome` has two new values, `ContentsUnreadable` and `ContentsIncomplete`.
- Archives written from now on are 4 bytes longer in Zstandard. Every Zstandard reader knows the field, and the `EBK1` layout is unchanged.

## Build/test evidence

- Baseline of the run: see [CODE-REVIEW-795F](CODE-REVIEW-795F.md).
- Debug and Release: 0 warnings, 0 errors. Tests: 890 in all, 885 passed, 0 failed, 5 skipped (the explicit large-file ones). Baseline: `docs/done/CODE-REVIEW-795F.md`.
- Two fix cycles: member names in new tests, then a check that failed without a log line, which a new test found.
- Every format cut short with a checksum made to fit it: the check fails, and so does a restore. The golden archives still verify and restore.
- The real window, run headlessly: the setting switched on and saved, a backup read back, one bit of the archive changed, a restore that asked and wrote nothing after Escape, and a verification that failed. I looked at the screenshots.

## Documentation sweep

- `README.md`: features, steps 8 and 9, and what deleting `settings.json` does.
- `CLAUDE.md`: the zip paragraph, the preferences, and a new invariant on `ArchiveReader`.
- `docs/QA-CHECKLIST.md`: 6.2, 6.4, 8.1 and 8.15 changed; 5.8, 6.6 and 8.17 added.
