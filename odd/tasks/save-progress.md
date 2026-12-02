# Adapt to the saved game (levers, walls, fights)

Objective: events already done in the save (levers, walls, locks, fights) do not have to be marked with F9.
Why: players install the guide mid-game. Owner: "a must", "as complete as possible".
Constraints: read-only; unknown means not done; no game files or dumps committed (only scene and object identifiers).
Authorized: UnityPy 1.25.4 in a throwaway venv to read the local scene bundles.
Route: inline (no delegation requested).

Finding: the game stores them in SceneData.instance.PersistentBools by (scene, id); id defaults to the
object name, scene to the base scene name. Graph events carry no object names, so they are matched by
scene, object name family and node area. An event is done only when every matched object is.

- [x] S1 Matcher from a dump of saved objects to graph events (tools/map_save_events.py), test first
- [x] S2 Dumper (tools/dump_saved_objects.py) and generated data/save_events.json
- [x] S3 Core: events done in the save, test first
- [x] S4 Plugin reads the save and the objects of the current room; package and deploy include the table
- [x] S5 README and verification; report covered and uncovered events

Acceptance: tests pass; coverage counts reported; checked in game against the owner's save (pending until observed).

Evidence: matcher tests RED then GREEN (11); core 109/109 (RED not observed for SaveEvents: output lost to a
shell error); Python 31/31; plugin builds without warnings. Dump: 590 rooms, 4205 saved objects.
Coverage: 248/365 events (switch 103/137, blockade 110/152, gauntlet 22/25, lock 7/8, miniboss 2/11,
boss 4/32); of those that open a way, 215/314. Matches are by name family and area: not verified one by one.
Review of 60fa8ba approved and acknowledged. Its advisory findings fixed afterwards: one object no longer
stands for two events (3 tests, RED observed for 2), and a missing table no longer stops the guide
(builds; no runtime test). Coverage now 217/365; of those that open a way, 186/314 (switch 86/129,
blockade 71/126, gauntlet 19/21, lock 5/8, miniboss 2/8, boss 3/22). These supersede the counts above.
In game (owner, 2026-12-03): no wrong needle or panel reported; log shows no mod errors, "Already done in
this save" 4 then 5, and the Silkspear step closing by itself. Which events matched is not logged.
Next step: publishing is the owner's decision. Earlier note: play with the owner's save and read the "Already done in this save" log line.
