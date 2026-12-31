# CODE-REVIEW-5DA5 — [Medium] Check an archive's contents

**Status:** DONE
**Type:** CODE-REVIEW (single-phase)
**Branch:** `review/code-review-5da5-check-contents`, cut from the run-branch tip.
**Run:** review/2026-12-31-solution-review-fixes

## Objective

An archive can be proved restorable without restoring it, with or without its checksum file.

## Finding

`SEC-01`, severity **Medium**, in [the review of 2026-12-31](../review/2026-12-31-solution.md), which gives the
full reasoning and the recommended fix. Locations at `64a19f5`:

- `src/Enigma.Backup.Core/Verification/VerificationService.cs:57-61, 83-94`
- `src/Enigma.Backup.Core/Restoring/RestoreService.cs:103-117`
- `src/Enigma.Backup.Core/Archiving/CompressionStreams.cs:38`

## Context & constraints

- The read must be the restore's own, or it proves something else: the traversal is shared, and only what happens to an entry differs.
- One read of the file for a tar; a zip is read by seeking, so its digest is a second read.
- A new profile field would raise the profile format for whoever uses it.

## Steps

1. Core: take the traversal out of `RestoreService` into an internal reader both services use; the check resolves every name and reads every byte, and writes nothing.
2. Verify: always read the contents after the digest; without a usable checksum file, read them anyway and say what that does and does not prove. `NeedsPasswordAsync` follows.
3. Restore (Desktop): with a checksum file, compare the digest first; on a mismatch ask before anything is written.
4. Backup (Desktop): the setting "Check each archive after writing it", off by default, in `settings.json`.
5. `CompressionStreams`: set `ZSTD_c_checksumFlag` on what is written.
6. Tests for each, and the golden archives.

## Acceptance criteria

- An intact but unrestorable archive fails its verification.
- An encrypted archive without a checksum file is fully verified with its password.
- Old archives still open.
- Debug and Release builds have zero warnings, and the whole suite passes against the run's baseline.

## Out of scope

- Repairing an archive.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| The option after a backup: profile or app | App setting | It is about caution, not about what is backed up, and needs no format change | A profile field |
| On by default | No | It reads everything back, which doubles the time on a slow drive | Yes |
| A mismatch before a restore | Ask | A damaged archive may be the only one left | Refuse; warn afterwards |
