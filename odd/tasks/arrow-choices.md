# Arrow choices in both guides

**Objective:** each guide lets the player choose the character's weapon, whose look follows its
upgrade level, or the game's mouse cursor. Own drawings, approved by the owner.

**Repositories:** this one (Shakraguide) and `corniguide-hollowknight`, branch `feat/arrow-choices` in both.

**Constraints:** read the save only; no game images committed; silk thread only with Hornet's needle;
the uncommitted needle fix in this repo stays out of these commits.

## Tasks (all direct inline: the session does not spawn writers unless asked)

- [x] A1 Hollow Knight: arrow choice in the core, nail and cursor art, F9 to switch, no silk, new ornament.
- [x] A2 Shakraguide: arrow choice in the core, needle and cursor art, row in Options > Mods.
- [x] A3 All tests and both plugin builds.
- [x] A4 Native review of each branch.
- [x] A5 Install both with the games closed.

**Acceptance:** the arrow follows `nailSmithUpgrades` / `nailUpgrades` (0-4); the choice is kept
between sessions; owner confirms it in play.

**Forecast:** about 600 authored lines across the two repositories, one branch each, no pull request yet.

**Evidence:** Hollow Knight 9fe024d, dc76135 (128 core and 31 tool tests, plugin builds).
Shakraguide: see the two `feat:` commits above this file (167 core and 50 tool tests, plugin builds).

**Review:** one reliability lens per repository, both approved and acknowledged on 2026-12-03.
Non-blocking follow-ups:

- Hollow Knight: the nail level is read from the save every frame; check that a missing field warns only once.
- Hollow Knight: no test checks that the committed art matches what the generator draws.
- Shakraguide: no test ties the cursor tip angle to the drawing in `tools/arrows.py`, and the
  `Arrow.cs` comment names the wrong script.
- Shakraguide: `Arrow.Other` is unused and untested.

**Installed:** both games, with them closed; DLLs, art and data match the build. The Shakraguide build
includes the uncommitted needle fix. A leftover `art/needle.png` stays in each mod folder, unused.

**Pending:** the owner confirms the arrows in play (F9 in Hollow Knight, Options > Mods in Silksong).

## After the first look (owner, 2026-12-03)

- [x] A6 Shakraguide menu: on the Arrow row, show the chosen arrow under the rows instead of over the
  title; move the panel sample a little lower (direct inline). Heading test seen failing first;
  169 core tests, plugin builds.
- [ ] A7 Install with Silksong closed (installed 2026-12-03, DLLs match the build); the owner still
  checks both samples on screen.

**Found while playing (not part of this feature):** in `Dock_01`, at the bench (19, 65), the needle
aims straight at the `Bone_East_01` exit (35, 8), down and to the right, while the way down is the
shaft on the left. The room is one map area with no coordinates (`deep-docks-bench-shaft#room`), so
nothing tells the guide about the shaft. An earlier play report shows the climb between x 5 and 20.

- [x] A8 Owner asked for the fix: hand-written turns in `data/passages.json`, aimed at spots the earlier
  report saw the player pass (direct inline). Test seen failing first; 182 core and 50 tool tests,
  plugin builds. Commit 07fb668. Risk assessment: medium, under budget, no review due.
- [x] A9 Install (done 2026-12-03, DLLs and passages match the build), and the owner walks down from the bench to check the needle.

Ruling: the turns only cover the bench side already walked (x 0-30, up to y 75); elsewhere in the
room the needle still aims straight at the exit.

Ruling: the top arrow is only hidden on the Arrow and Panel style rows; on the other rows it still
draws over the menu title.

## After the second look (owner, 2026-12-03)

- [x] A10 Menu: arrow sample twice as large, panel sample a little higher (3dd75dc); plugin compiles. Not installed yet.
- [x] A11 New Shakraguide mark, approved by the owner from a sketch: a white head with the horned mask,
  slit eyes and thin curled antennae, nothing below the chin, in the style of the former Cornifer head
  (a coloured full figure was rejected). Title screen mark and README banner; 51 tool tests. The Hollow
  Knight mark stays.
- [ ] A12 Install the mark and the larger menu samples (done 2026-12-03, DLLs, art and data match the
  build), and the owner checks them in play.

**Second review** (a5e2f81..e2537ab, one reliability lens): approved and acknowledged. Non-blocking:

- The menu sample reads the save before the guide has loaded (GameState.Read returns null with no save).
- The passage file catch misses UnauthorizedAccessException.
- A passage with a reversed range is accepted and never matches.
- A passage test fails unclearly if the data file is missing.

- [x] A13 Owner: the mark crowds the left corner; move it to the right side of the title screen, same height
  (mirror of Team Cherry's place). Plugin compiles; no automated test, it only moves a Unity object.
  Installed 2026-12-03, DLLs match the build; the owner saw it on the title screen: "perfecto".

**Play report, 2026-12-03 17:27:** from the bench (19, 65) the needle aimed (7, 52), then (20, 18),
then the exit (35, 8), and the owner reached it: "parece que la aguja va mejor". Next room
(Bone_East_01), objective "lever here" up and to the left: the owner reached height 36, went back and
forth around the area edge there and left; the report ends before the lever. Not explained yet.

## Third play (owner, 2026-12-03)

- [ ] A14 Two guide faults seen in the play report, owner asked to fix both (direct inline). In
  `Ant_04_left` a jump put the position on a ledge the map only leaves with a dash, so the needle
  vanished: the guide now keeps routing from the area just left while it is close. From the lower
  spire the guide sent the player west because the map asks an ability to climb `Bone_East_04`; the
  owner climbed it with none, recorded in `data/seen_ways.json`. Tests seen failing first. Owner
  checks both in play after installing.

**Asked next:** tell apart the easiest way from the fastest one. Not designed yet.
