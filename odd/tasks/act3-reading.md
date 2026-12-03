# Read Act 3 events from the save

Why: coverage fell from 59 % to 57 % when the map gained Act 3 events the matching skipped.

- [x] R1 Second pass for Act 3 only events, never taking an object an earlier event could claim
- [x] R2 Act 3 named objects no longer count as part of an earlier fight

Results: 217 to 228 of 383 (60 %). One earlier Hunter's March fight waited for an Act 3 object and could
never be read before Act 3; fixed. The matches come from object names and positions: none seen in play.
