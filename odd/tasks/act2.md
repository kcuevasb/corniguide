# Act 2 objectives

Objective: the guide continues after the Last Judge to the end of Act 2.
Why: owner wants the route to finish the game; 100 % comes later.
Constraints: unknown requirement = blocked, never guessed; every save field checked in the game's code;
three languages; read-only.

## Blasted Steps gap (investigated, not closed)

Coral_02 (blasted-steps-toll-bench-bottom): every way from the lower left to the top entrance needs
Clawline, Faydown Cloak or Silk Soar in the source data. The room has an UmbrellaWindRegion (speedX 3,
horizontal) over its upper part that the source data ignores. Its direction and reach are not proven, so
no edge was added. A player's report crossing that room would settle it.
The gap only affects guiding to the Last Judge; it does not block Act 2 steps.

## Steps (not played)

Order from the Nintendo Life progression guide (read 2026-12-03), except that the Vaultkeeper's melody
moved after Faydown Cloak: the map reaches it only with that cloak. Each save field was found inside the
scene where it is used (string search of the scene's components); none was observed in a real save.

| # | Step | Save field | Map node |
|---|------|------------|----------|
| 1 | Reach Songclave | visitedEnclave | choral-chambers/songclave#base |
| 2 | Cogwork Dancers | defeatedCogworkDancers | cogwork-core/cog-dancers#bossarena |
| 3 | Clawline | hasHarpoonDash | underworks/underworks-clawline-room#main-side-door |
| 4 | Faydown Cloak | hasDoubleJump | mount-fay/fayforn#fayforn |
| 5 | Vaultkeeper's melody (Library_08) | HasMelodyLibrarian | whispering-vaults/whispering-vaults-bench#cardinius |
| 6 | Architect's melody (Cog_09) | HasMelodyArchitect | cogwork-core/cogwork-core-architect-s-melody#melody-puzzle |
| 7 | Conductor's melody (Hang_12) | HasMelodyConductor | high-halls/high-halls-conductor#room |
| 8 | Play the three at the statues (Cog_Dancers) | UnlockedMelodyLift | cogwork-core/cog-dancers#bossarena |
| 9 | Final boss, Cradle_03 | CompletedEndings, any value but None | the-cradle/act2-gms-arena#arena |

Open: step 8's meaning and step 9 need a real save to confirm. CompletedEndings is a flags value
(None=0), so its step needs a "not zero" condition; `equals` cannot say that.

## Map gaps (RealGraphTests walks the route and asserts them)

The test walks like a player who does what the guide asks and keeps it done. An earlier version did not,
and reported gaps at the Conductor's room and the statues that do not exist.

| Gap | State |
|-----|-------|
| Mount Fay climb | Closed: the source's rules ask no technique for a pogo of difficulty "none" |
| Way back from the Conductor's room | Not a gap |
| Clawline | Open: the room, door included, needs Faydown Cloak, and the cloak needs Clawline |
| From Faydown Cloak to the Vaults | Open only without the Slab Entrance Switch, which is read from the save |

Clawline needs evidence from a real player (report crossing the Underworks east shaft) before any edge
is added. Step 3's node is the room's door, `underworks/underworks-clawline-room#main-side-door`.

## Tasks

- [x] A1 Find each save field (found in game files; unconfirmed in a real save)
- [x] A2 Map node per step: chosen and walked in a test; the Clawline gap stays open
- [x] A3 state:act-2 / mapper:act-2 open once act2Started; each melody opens what asks for it
- [x] A4 Not needed: the walked route asks for no count: requirement
- [x] A5 Nine objectives in es, en, zh; done "atLeast"; Act 1 fights and bells "passedBy" act2Started.
      Game names added for Cogwork Dancers and Grand Mother Silk (journal keys); Clawline, Faydown Cloak,
      Songclave and the melodies stay in English (no key confirmed)
- [ ] A6 Version, build in game, publish (owner's decision). README already covers Act 2

Next step: A6. The Clawline step will say it knows no route until a report closes the gap.

## Verification and review

- 83b9b11: 121/121 core tests, 37/37 Python tests, plugin compiles (not deployed, not run in game).
- Native review: assessed medium and due (range 60fa8ba..83b9b11); owner granted it; it was refused with
  lens_context_budget_exceeded (lineage review-35cc8280eb7a4e41), so this range is not reviewed.
- Map gap work (free pogos, walking test): 121/121 core, 39/39 Python, plugin compiles; not run in game.
  Not reviewed: the pending range contains the one refused above, so it cannot fit the reviewer either.
- A5: 129/129 core, 39/39 Python, plugin compiles; not installed or run in game; not reviewed.
