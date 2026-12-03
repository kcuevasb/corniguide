# Another way after a fight that keeps beating the player

**Objective:** when a fight on the way keeps killing the player and the map knows a route that does
not need it, offer that route. Shakraguide first.

**Why:** the owner finds some fights too hard ("es una locura lo dificil que es esto"). Easy fights
are fine to do, so the guide must not avoid fights as such. The map does not rate fights, and the
guide never guesses: the player's own deaths show which one is hard.

## Design agreed with the owner (2026-12-03)

- The guide routes as today.
- After **5 deaths** to the same pending fight (boss, miniboss or arena), and only when another route
  exists without that fight, the panel offers it. A key takes it; the same key goes back.
- Nothing changes until the player presses the key.
- No offer when the fight is the objective itself or is the only way.

## Approaches considered

| Approach | Trade-off |
| --- | --- |
| Menu option "fewest fights" | Set once, but avoids easy fights too: rejected by the owner |
| Key on every fight to ask for another way | Player decides, but has to remember it |
| Offer after repeated deaths (chosen) | Appears only where it hurts; needs a death count |

## Calls made by the assistant (owner can change them)

- A death counts for the pending fight when the player dies in that fight's room.
- The count is kept in the mod's own file, per save slot. The save is never written.
- The key is `F11`, configurable.
- A way round does not walk through the fight's area; from inside it, the way out still counts.
- The choice is forgotten at the title screen, like `F7`-`F9`; the count of deaths is kept.

## Facts checked

`HeroController` has `cState.dead` and an `OnDeath` event; `PlayerData` has `profileID`. Not yet
seen working in play.

## Not included

A "fastest route" by real distance and skill moves: left for later.

## Tasks

- [x] B1 Core: route that treats a given event as unobtainable. Test first.
- [x] B2 Core: death count per save slot and fight, offer at 5. Test first.
- [x] B3 Plugin: detect deaths, keep the counts, the offer line and the key.
- [ ] B4 All tests, build, install on the owner's word, owner checks in play.

## Evidence

- Tests seen failing before the code, then 205 C# (200 for the committed tree) and 53 Python pass.
- The plugin compiles with 0 warnings. Not installed, not seen in play.
- Real map with every ability, from the areas next to each arena: 17 of 76 fights can be the pending
  one, 13 of those have a way round (Skarrgard among them). With no ability: 10 and 2.
- Route: inline.

## Next step

Install on the owner's word, then check in play that a death is logged in the play report.
