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
| 3 | Clawline | hasHarpoonDash | underworks/underworks-clawline-room#clawline-statue |
| 4 | Faydown Cloak | hasDoubleJump | mount-fay/fayforn#fayforn |
| 5 | Vaultkeeper's melody (Library_08) | HasMelodyLibrarian | whispering-vaults/whispering-vaults-bench#cardinius |
| 6 | Architect's melody (Cog_09) | HasMelodyArchitect | cogwork-core/cogwork-core-architect-s-melody#melody-puzzle |
| 7 | Conductor's melody (Hang_12) | HasMelodyConductor | high-halls/high-halls-conductor#room |
| 8 | Play the three at the statues (Cog_Dancers) | UnlockedMelodyLift | cogwork-core/cog-dancers#bossarena |
| 9 | Final boss, Cradle_03 | CompletedEndings, any value but None | the-cradle/act2-gms-arena#arena |

Open: step 8's meaning and step 9 need a real save to confirm. CompletedEndings is a flags value
(None=0), so its step needs a "not zero" condition; `equals` cannot say that.

## Map gaps (RealGraphTests asserts them)

- Clawline room: entered only with Clawline or Faydown Cloak in the source data.
- Mount Fay: climbed only with `mapper:enemy-type-pogo:Peaks Drifter:none`; whether "none" means no
  special technique is not confirmed, so the converter still rejects it.
- No way back out of `mount-fay/fayforn#fayforn` or of the Conductor's room (one-way or fast travel,
  which the graph does not model). The guide would say it knows no route from there.

## Tasks

- [x] A1 Find each save field (found in game files; unconfirmed in a real save)
- [ ] A2 Map node per step: chosen and tested, but the four gaps above stay open
- [x] A3 state:act-2 / mapper:act-2 open once act2Started; each melody opens what asks for it
- [ ] A4 count: requirements read from the save where Act 2 needs them (silkheart)
- [ ] A5 Objectives with texts in es, en, zh and game names; "not zero" done condition
- [ ] A6 README, version, build; publishing is the owner's decision

Next step: close the A2 gaps before A5, or the needle goes silent in the middle of Act 2.

## Verification and review

- 83b9b11: 121/121 core tests, 37/37 Python tests, plugin compiles (not deployed, not run in game).
- Native review: assessed medium and due (range 60fa8ba..83b9b11); owner granted it; it was refused with
  lens_context_budget_exceeded (lineage review-35cc8280eb7a4e41), so this range is not reviewed.
