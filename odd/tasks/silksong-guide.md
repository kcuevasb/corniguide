# silksong-guide

- Objective: BepInEx mod showing an arrow and the next objective for the Act 1 main route.
- Why: the player gets lost and wants to know where to go.
- Spec: `silksong-guide-design.md`. Plan (steps and acceptance criteria): `docs/superpowers/plans/2026-12-02-silksong-guide.md`.
- Constraints: read-only on game state; unknown requirement = blocked; no game binaries committed; installs are done by the player.
- Branch: `feat/prototype`. Route: direct inline. Delivery strategy: ask-on-risk (local only, no remote).

## Tasks
- [x] T1 Plugin loads and draws: confirmed by the player on the title menu, commit 7dd21f8 (room changes checked with T2)
- [x] T2 Arrow to a visible exit: player confirmed it turns, no HUD overlap (screenshot); room change not yet observed. b4e528e
- [x] T3 Graph conversion (`py -m unittest tests/test_build_graph.py`): 8/8, commit c33256e
- [x] T4 Pathfinding core (`dotnet test`): 7/7, commit 422fddb
- [ ] T5 Objectives and Act 1 list
- [ ] T6 Integration
- [x] T7 Current area by rectangle containment (fixes the exit flapping seen in Tut_01): d5a6387
- [x] T8 Arrow follows the path area by area inside the room: f122e9b, plugin 0.4.0 deployed; in-game check pending

## Progress and evidence
- 2026-12-02: .NET SDK 8.0.428 present; save backup present; r2modman/BepInEx not found.
- Order change: T3 and T4 first, because they can be verified without BepInEx.

- Finding: story events gate routes. Rooms reachable from the start: 4 without events, 77 with all events granted (204 with dash, cloak, cling grip too). Open decision: route through the event location first (needs room events in the graph).
- Review after T4: granted, but refused (lens_context_budget_exceeded, generated graph.json too large). T3 and T4 are unreviewed.

- Story gates (user decision): route to the event first. Python 10/10, dotnet 12/12. Rooms reachable from start: 62 with silkSpear, 171 with dash, cloak, cling grip too.
- For T6: legend text for `Route.PendingEventId` by event kind; abilities now include `silkSpear`.

- BepInEx 5 (pack 1.0.3, sha256 a343275c...) installed manually into the game folder at the user's request. T1 plugin builds (0 errors) and is deployed; in-game check pending.

- Review: range from cc96dfd was due but contains the regenerated graph.json (known budget refusal); from 49351ea: medium, under_budget (T1, T2 pending in the slice).

- T5/T6 built and deployed, 28 dotnet tests. Rulings: Swift Step before Lace (graph needs dash); spike pogo is normal play; Last Judge has no known route (kept, shows 'Sin ruta conocida'); F9 added to mark a pending event done; core Navigator holds the decision logic.
- In-game check of T6 pending. Whole-branch review pending.

- T7/T8: dotnet 36/36, Python 10/10, every area of the first four rooms has a route to Moss Mother (offline). Review assessment from a5ae8b5: medium, under_budget.
- Known limit: the route has the fewest steps, not the shortest distance.
- In-game report (chapel): arrow aimed up-left at a floor-level passage. Fixed in 0.4.1: side-by-side areas and the goal area keep the player's height; log now records position and target. dotnet 39/39.
- 2026-12-02: player confirmed in game (screenshot, chapel bench) that the arrow now points left with 0.4.1.
- 0.4.2: the chapel bench floor lies on the line between two areas (log: at y 8 it aimed up). Areas are now looked up 1 unit above the player first. dotnet 42/42; in-game check pending.
- 2026-12-02: player answered yes in game with 0.4.2 (screenshot at the bench: arrow right, matching log (90, 4) -> (101, 8)). The log still shows brief "up" aims at x 101, y 6-7, where the climb is.

## Next step
Player checks in game that the arrow follows the natural path (T6, T8).
