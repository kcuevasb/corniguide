# Players send game reports

Objective: players help complete the map by attaching a report to a GitHub Issue.
Why: only about 59 % of levers, walls and fights are read from the save, and few routes have been played.
Decided by the owner: Issues (not a folder in the repo); coverage shown at the top of the README.
Constraints: the report holds only the mod's own data (no paths, user names, other mods or times); it is a
local file the player chooses to attach. Do not call coverage "accuracy": it has not been measured.
Route: inline.

- [x] R1 Core report writer: capped, no repeated lines, test first
- [x] R2 Plugin writes kepa-report.log: panel and positions, events read as done, F7/F8/F9
- [x] R3 Issue form, README coverage line (checked by a test) and how-to
- [x] R4 Version 0.10.0, verification, install

Publishing (push, release) is the owner's decision; the how-to needs the 0.10.0 release to be true.

Evidence: report writer tests RED (type missing) then GREEN, core 112/112; coverage test RED then GREEN,
Python 35/35; plugin builds without warnings. The report file and the Issue form are not tried yet
(no game session, form not on GitHub until pushed).
Next step: play once and read the report; then the owner decides on publishing 0.10.0.

- [x] R5 No panel inside memories the map does not know (found in the first report: "Sin ruta conocida"
  in Memory_Silk_Heart_BellBeast). Test RED then GREEN, core 116/116; not yet seen in game.

First report in game (owner, 2026-12-03): 49 lines, no paths or user names, 5 events read as done.
