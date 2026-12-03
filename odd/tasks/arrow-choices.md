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
- [ ] A4 Native review of each branch.
- [ ] A5 Install both with the games closed.

**Acceptance:** the arrow follows `nailSmithUpgrades` / `nailUpgrades` (0-4); the choice is kept
between sessions; owner confirms it in play.

**Forecast:** about 600 authored lines across the two repositories, one branch each, no pull request yet.

**Evidence:** Hollow Knight 9fe024d, dc76135 (128 core and 31 tool tests, plugin builds).
Shakraguide: see the two `feat:` commits above this file (167 core and 50 tool tests, plugin builds).
