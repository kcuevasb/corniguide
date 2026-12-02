# Silksong in-game guide: design

Date: 2026-12-02. Status: waiting for approval.

## Intent
Silksong is easy to get lost in. The mod shows an on-screen arrow toward the next objective, so the player stops wandering. Longer term it covers both finishing the game and reaching 100%.

## Goals (first version)
- PC, Steam copy, single player.
- Act 1 main route only.
- The mod picks the next objective from an ordered list, skipping what the save already has.
- An arrow points to the exit of the current room that leads there, and updates on every room change.

## Non-goals (later)
- Acts 2 and 3, and 100% collectibles ("nearest pending item" mode).
- Fast travel (Bellway, Ventrica) in route calculation.
- Platforming path inside a room. The arrow points at the exit, not how to jump there.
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
- **Arrow target:** among the room's transition points, pick the one leading to the next room on the path.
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
