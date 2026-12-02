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

KEPA look (plan `docs/superpowers/plans/2026-12-02-kepa-look.md`, route: direct inline):
- [x] K1 Own art (needle, flourish, banner, emblems): 69eb3a9, `py -m unittest tests/test_make_art.py` 5/5
- [x] K2 Emblem per objective kind: d866485, dotnet tests
- [x] K3 Silk chain: 18bdd93, dotnet 58/58
- [x] K4 Needle and silk on screen: 2ab0228, build 0 errors, deployed; not seen in game
- [x] K5 Three panel styles, F10, name KEPA 0.5.0: 2ab0228, build 0 errors, deployed; not seen in game
- [x] K6 Player in-game check of the look: "Se ve perfecto" (Deseo style, screenshot); texts overlapped the lower flourish
- [x] K7 Panel texts clear of the flourishes: 5901329, dotnet 60/60; in-game check pending
- [x] K8 ModMenu 1.0.0 and dependencies installed with the user's permission (ruling: no separate plan, the design was already approved)
- [x] K9 Options > Mods > KEPA screen with style preview, 0.6.0: build 0 errors, deployed; in-game check pending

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

- 2026-12-02 KEPA look: dotnet 58/58, Python 10/10 and 5/5, plugin and art deployed. Ruling: K4 and K5 share commit 2ab0228 (the overlay rewrite ties them). Banner text height estimated offline: longest objective ends at 206 of 272 art units.
- Review assessment from a5ae8b5: medium, slice budget reached; the full range was refused (lens_context_budget_exceeded). Slice from d866485 (lineage review-cb263570e8e6b717) granted; the reviewer did not run because the Claude CLI sign-in expired. T5-T8 and K1-K2 stay unreviewed.

- K7-K9 not reviewed: the open review (lineage review-cb263570e8e6b717) needs a working `claude` sign-in and covers the code before these changes.

- 2026-12-02: no "Mods" entry in game. Cause: ModMenu 1.0.0 throws MissingMethodException with UnityHelper 1.0.1; updated to 1.2.0 with the user's permission.
- K10 (user decision): KEPA opens from the title menu's Extras, not from Options. 0.6.1: build 0 errors, dotnet 60/60, deployed; in-game check pending. Extras button hierarchy, back navigation and the style preview are unverified. Not reviewed.

- 0.6.1 in game: Options shows an empty "Mods" (ModMenu's own, it now loads) and no KEPA in Extras. Log: the button copied was NoButton inside the hidden ImportSavePrompt. 0.6.2 copies CreditsButton and logs the screen layout. In-game check pending.

- 2026-12-02: player confirmed KEPA opens from Extras and the settings screen works; the style sample covered the values.
- K11 (user request) 0.7.0: sample moved under the rows (banner shrunk to fit), KEPA mark and version on the title screen beside Team Cherry's, debug layout log removed. Build 0 errors, dotnet 60/60, deployed; in-game check pending. Not reviewed.

- 0.7.0 in game: title mark shown but misaligned. 0.7.1 (user request): name in lower case "kepa", game's version font borrowed at runtime, positions matched to Team Cherry's mark; ModMenu's empty "Mods" button removed through its own RemoveModsButton when no other plugin is installed. Build 0 errors, dotnet 60/60, deployed; in-game check pending. Not reviewed.
- 0.7.2 title logo: own drawing of Cornifer's head (user chose sketch 2, then sent a reference picture, not committed). art/logo.png, make_art tests 6/6, deployed; in-game check pending.
- 0.7.2 in game: title mark too big and in another font; ModMenu's "Mods" removal failed (log: "Non-static field requires a target").
- K12 (user decision, supersedes K10): KEPA is listed under Options > Mods through ModMenu; the Extras button and the "Mods" removal are deleted. 0.7.3 also sizes and places the title mark from measurements of Team Cherry's, with the name in Calibri Bold (compared glyph for glyph). Build 0 errors, dotnet 60/60, deployed; in-game check pending. Not reviewed.
- 0.7.3 in game: still not alike. Measured on the player's screenshot: same width per glyph, but Team Cherry's letters are 10 % taller and smoother; their logo is a solid compact shape (130x107 px) against our thin outline (120x141 px). 0.7.4 stretches the name 1.1x vertically, renders text at 2x, and raises the version 3 px. Build 0 errors, dotnet 60/60, deployed; in-game check pending. Not reviewed. A solid logo mockup awaits the user's approval.
- In game (0.7.3): player reported the guide text never changing, the guide staying up during dialogues, and fonts still unlike Team Cherry's. Approved the solid logo.
- K13 0.7.5: after Moss Mother the text did change (log), to a vague "supera el combate" that read as the same fight; it is a gauntlet in The Marrow on the way to Silkspear (per the upstream graph, unverified in game). Pending steps now name their area, and an event counts as done when the player walks through what it closed (kept until restart). The guide hides when `GameCameras.IsHudVisible` is false (unverified in game). Solid logo in. A temporary "MARK" log of the title hierarchy will drive the exact font copy. dotnet 65/65, python art and graph tests pass, build 0 errors, deployed. Not reviewed.
- 0.7.5 in game: player confirmed the guide hides during dialogues ("Perfecto") and asked why the text had not changed. Log: still on the way to Silkspear (Bone Bottom, bellway), The Marrow not visited, so no change is expected. Web walkthrough summaries agree Silkspear is reached through The Marrow; the specific arena fight stays unverified.
- K14 0.7.6: the log showed Team Cherry's name is drawn inside their logo image (no font to copy) and the number is a Perpetua uGUI text. The title mark is now a copy of their object: same number text, size, scaling and fades; our logo and "kepa" placed in the same box. IMGUI mark and temporary dump removed. Build 0 errors, deployed; in-game check pending. Not reviewed.
- 0.7.5 in game: the guide pointed straight into a wall. Log: "Passed left-of-gauntlet -> gauntlet-arena" although the arena wall was still closed; the rough area boxes meet inside that wall, so the K13 crossing detection marked the fight done. K13's detection is removed.
- K15 0.7.7: a closed way cannot move the player into the next area within 3 units of the previous one (unit test and a real-data test at the logged spot); pending steps show "(F9: hecho)". dotnet tests pass, build 0 errors, deployed; in-game check pending. Not reviewed.
- In game: needle pointing down above the lava (Bone_02) instead of up. The running game was still 0.7.5 (log), so its false marks were live; separately, the waypoint was the middle of the gap between two areas that do not touch, which lies below once you have climbed past it.
- K16 0.7.8: past the middle of a gap the needle heads on to the next area, never back (real-data test at that spot, RED then GREEN). dotnet 67/67, build 0 errors, deployed; in-game check pending. Not reviewed.
- K17 0.7.9 (user: the needle must follow where Hornet is, also when going back): between area boxes the last area is now remembered only within 20 units, then the closest one takes over; the log records the position every 15 units moved. RED then GREEN, dotnet 68/68, build 0 errors, deployed; in-game check pending. Not reviewed.
- K18 0.7.10 (user: a stutter when the game starts): measured on .NET 8, loading the 1.3 MB graph takes ~90 ms and ran on the main thread in Awake. It now loads in a background task, which also compiles the route code with a throwaway route; held abilities are recomputed twice a second, not every frame. Timings are logged. No unit-testable seam (plugin glue); dotnet 68/68, build 0 errors, deployed. Whether this was the stutter is unverified. Not reviewed.
- 0.7.10 in game: player confirmed the stutter, which came just before the title menu appeared, is gone.

## Review and publish preparation (0.7.11)
- Inline code review of `main...feat/prototype`: 10 findings, all fixed. Skips now live in `StepCursor`; skips and F9 marks reset at the title; step keys need a visible panel; route lines are Debug level.
- README with its own banner (`docs/banner.png`, drawn by `tools/make_art.py`).
- Checks: 77 core tests, 17 Python tests, build with no warnings. Not yet checked in game.

## Next step
Player checks the title mark (copy of Team Cherry's) and that the needle follows Hornet going forward and back.
