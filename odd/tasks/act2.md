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

## Order (one source, not played)

Nintendo Life progression guide, read 2026-12-03. Save fields exist in PlayerData; none observed in game.

1. Choral Chambers, then Songclave (field: to find)
2. Cogwork Dancers: defeatedCogworkDancers
3. Vaultkeeper's melody, Whispering Vaults: HasMelodyLibrarian
4. Clawline, Underworks: hasHarpoonDash
5. Faydown Cloak, Mount Fay: hasDoubleJump
6. Architect's melody, Cogwork Core top: HasMelodyArchitect
7. Conductor's melody, High Halls: HasMelodyConductor
8. Play the three at the statues: UnlockedMelodyLift (meaning to confirm)
9. Final boss, The Cradle (field: to find; the source does not name it)

## Tasks

- [ ] A1 Confirm each field and find the two missing ones in the game's code
- [ ] A2 Pick each step's map node; a test that every step is reachable in order
- [ ] A3 Act conditions: state:act-2 / mapper:act-2 open once act2Started
- [ ] A4 count: requirements read from the save where Act 2 needs them (silkheart)
- [ ] A5 Texts in es, en, zh and game names
- [ ] A6 README, version, build; publishing is the owner's decision

Next step: A1.
