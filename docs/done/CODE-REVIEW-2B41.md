# CODE-REVIEW-2B41 — [Low] Record the blocking bridge

**Branch:** `review/code-review-2b41-blocking-bridge`
**Run:** review/2026-12-31-solution-review-fixes

## Summary

The container streams offer the synchronous calls that every stream has to, and answer them by blocking on their
asynchronous ones. That is now a recorded exception, in `CLAUDE.md` and at the code, with the condition for removing
it. A test proves that no encrypted backup, verification or restore ever takes that way, including one that stops
half-way and closes an unfinished stream.

## Files/modules touched

- Created:
  - `docs/done/CODE-REVIEW-2B41.md`
  - `tests/Enigma.Backup.Core.Tests/Encryption/BlockingBridgeTests.cs`
  - `tests/Enigma.Backup.Core.Tests/TestSupport/BlockingCalls.cs`
- Modified:
  - `CLAUDE.md`
  - `docs/plan/CODE-REVIEW-2B41.md`
  - `docs/roadmap.md`
  - `src/Enigma.Backup.Core/Encryption/Blocking.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| How does the test see a call inside internal types? | It listens to the runtime's own task events | The bridge starts a task, and the event is raised on the thread that starts it, so the call stack names the bridge. Nothing has to be opened up or wrapped |
| How is the test kept from passing because it sees nothing? | One test uses the bridge on purpose | If a runtime ever stops raising the event, that one fails |

## Deviations & follow-ups

- The remark in `Blocking` said that nothing waits on I/O while the thread is held. It does, so the remark now says so.
- The control test finds `Blocking` by its name through reflection. Renaming the class fails the test rather than hiding it.

## Build/test evidence

- Baseline of the run: see [CODE-REVIEW-795F](CODE-REVIEW-795F.md).
- Debug and Release: 0 warnings, 0 errors. Tests: 915 in all, 910 passed, 0 failed, 5 skipped. Baseline: `docs/done/CODE-REVIEW-795F.md`.
- No fix cycle. In a scratch copy, a synchronous copy in the reader and then a synchronous close of the encrypted stream: the tests fail for both, in Debug and in Release. The copy is deleted.

## Documentation sweep

- `CLAUDE.md`: a new invariant on `Blocking`.
