# Silksong in-game guide: design

Date: 2026-12-02. Status: waiting for approval.

## Intent
Silksong is easy to get lost in. The mod shows an on-screen arrow toward the next objective, so the player stops wandering. Longer term it covers both finishing the game and reaching 100%.

## Goals (first version)
- PC, Steam copy, single player.
- Act 1 main route only.
- The mod picks the next objective from an ordered list, skipping what the save already has.
- An arrow points along the way there: to the next area inside the room, then to the exit.

## Non-goals (later)
- Acts 2 and 3, and 100% collectibles ("nearest pending item" mode).
- Fast travel (Bellway, Ventrica) in route calculation.
- Jump-by-jump platforming path. The arrow guides area by area, not ledge by ledge.
- Public release, settings menu, translations.

## Anti-goals
- Sending the player through an exit they cannot pass yet. Saying "no route known" is better.
- Writing to the save file or changing gameplay.

## Approaches
| Approach | Trade-off | Decision |
|---|---|---|
| Ordered objective list | Predictable and easy to fix; the list is hand-written | **Chosen** |
| Nearest reachable item | No list; ignores story order and can wander | Later, for 100% |
| Player picks the destination | Simplest, no spoilers; does not say where to go | Rejected |

## Design
- C# plugin on BepInEx 5 (BepInExPack_Silksong). Reads game state only.
- **Room graph:** from `Batatvideogames/silksong-archipelago-randomizer` (MIT), keeping its license notice. `room_graph_data.json` has connections and requirements; `map_logic.json` has game scene names and area bounds.
- **Objective list:** a JSON file, editable without recompiling. Each step has a name, a target room or area, and the save condition that marks it done. Written from public guides; a sensible route, not a proven optimal one.
- **Progress:** the current objective is the first step whose condition is false.
- **Pathfinding:** breadth-first search over the graph, using only connections whose requirements the save meets. Unknown requirements count as blocked.
- **Arrow target (changed 2026-12-02, player choice "by areas"):** if the next step of the path stays in the room, point at the passage between the current area and the next one; once there, at the next area's centre. If the next step leaves the room, point at the matching transition point. Shortcuts appear by themselves when abilities open new connections.
- **Current area:** the smallest area rectangle containing the player; between rectangles, keep the last one.
- **Rejected:** reading terrain collisions (finer, but needs a model of Hornet's movement). Rooms with a single area still get a straight line.
- **Arrow:** small, fixed at the top centre of the screen, level with the game's health display. It never moves; it rotates every frame to the direction from Hornet to the target, in a straight line.
- **Legend:** small box at the top of the right third, horizontally centred in it and level with the health display. A "Siguiente objetivo" header, then two short lines: what to do, and where. Text is in Spanish.
- **Story gates (added 2026-12-02):** when a boss, lever or door blocks the way, the arrow leads there first and the legend says what to do, in Spanish by kind (boss, switch, lock). If the player already did it and the mod cannot tell, this can cause a detour.
- **Hotkeys:** one hides the whole overlay; two others skip or go back a step, to correct a wrong detection.

### Screen layout (approved sketch)
```
+--------------------+--------------------+--------------------+
| health and silk    |       arrow        |  [ next goal    ]  |
| (game HUD)         |                    |  [ what / where ]  |
|                    |                    |                    |
|                    |                    |                    |
|                    |                    |                    |
|                    |                    |                    |
+--------------------+--------------------+--------------------+
```
The overlay must not cover the game's own HUD; check this on the player's resolution.

## Checked so far
- The game is installed.
- 527 of 528 scene names in the graph data match scene files of the installed game (`Cog_11` does not).

## Not verified yet (first things to test)
1. A BepInEx plugin loads and draws on this game version.
2. The game exposes transition points with their destination scene at runtime.
3. Graph requirements can be mapped to save data.
4. Accuracy of the graph itself.

If 1 or 2 fails, stop and revisit the design.

## Constraints and setup
- No .NET SDK was found, and BepInEx was not seen in the game folder. Installing either needs explicit approval.
- Back up the save before the first modded run.
- In-game testing is done by the player.

## Build order
1. Plugin that shows the current scene name.
2. Arrow to a hard-coded neighbouring room.
3. Pathfinding with requirements.
4. Objective list and save detection for Act 1.

## Left to the builder
Code structure, arrow art, hotkey defaults, data conversion format, tests for pathfinding.

## KEPA: look and settings (approved 2026-12-02)

Intent: make the mod look like part of the game before the repository is made public.

- **Name:** the mod is called Shakraguide (KEPA up to 0.10.0, Corniguide up to 0.11.1). The plugin identifier stays `kepa.silksong.guide`.
- **Arrow:** Hornet's needle: long faceted blade, short neck, small ring, no crossguard. Three evenly spaced red wraps sit only on the metal at the back of the ring; the loose end hangs from the middle one and swings (a point chain) with the needle's turning and Hornet's movement.
- **Objective emblem:** a red mark above the header by kind: boss, bell shrine, ability, lever, lock.
- **Panel styles, player's choice:** "Deseo" (default: translucent black, white flourishes), "Discreto" (no background), "Estandarte" (dark red banner).
- **Settings:** Options > Mods > KEPA, through Silksong.ModMenu: guide on or off, route (finish the game; 100 % shown as coming soon), panel style with a preview on the right.
- **Art:** drawn for this project. No game images or fonts in the repository.
- **Order:** look, then settings menu, then Acts 2 and 3 with the 100 % route, then publication.
- **Not verified:** Silksong.ModMenu with this game version (players would need to install it), and whether it allows the side preview. Installing it needs the player's approval.
