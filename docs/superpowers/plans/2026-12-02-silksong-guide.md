# Silksong In-Game Guide Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A BepInEx mod that shows an arrow and the next objective for the Act 1 main route.

**Architecture:** A pure C# core (graph, requirements, pathfinding, objectives) with unit tests and no Unity references, plus a thin plugin that reads game state and draws. A Python script converts the randomizer data into one compact graph file at build time.

**Tech Stack:** C#, .NET SDK 8, netstandard2.1, xUnit, BepInEx 5 (BepInExPack_Silksong 1.0.3), Unity 6000.0.50f1, Newtonsoft.Json, Python 3 (`py`).

**Spec:** `silksong-guide-design.md`

## Global Constraints

- Read game state only; never write the save file or change gameplay.
- Unknown requirement = blocked. Prefer "Sin ruta conocida" over a wrong exit.
- Arrow: small, fixed top centre, level with the health display; rotates every frame, straight line from Hornet to the target.
- Legend: small box, top of the right third, header "Siguiente objetivo", then what and where, in Spanish.
- The overlay must not cover the game's own HUD.
- Code, comments and commits in English. Conventional commits, no AI attribution lines.
- Keep the MIT notice of `Batatvideogames/silksong-archipelago-randomizer` in `data/NOTICE.md`, with the source commit hash.
- Game binaries are never committed. Local paths go in the ignored `Local.props`.
- Installing software, and the first modded run (after a save backup), need the player.

## Review Focus

1. Current scene missing from the graph (e.g. `Cog_11`): arrow hidden, "Sin ruta conocida".
2. Only route needs an unmapped requirement: same message, never another exit.
3. Player did a later step first: it is skipped when reached.
4. Title menu, loading or cutscene without Hornet: overlay hidden.
5. Broken `objectives.json`: one error in the log and the legend; the game keeps running.

## Files

```
tools/build_graph.py        upstream JSON -> data/graph.json
data/tokens.json            requirement token -> ability | "always" | "never"
data/graph.json             generated
data/objectives.json        ordered Act 1 steps
src/Guide.Core/             Graph.cs, Pathfinder.cs, Objectives.cs
src/Guide.Plugin/           Plugin.cs, GameState.cs, ExitLocator.cs, Overlay.cs
tests/Guide.Core.Tests/
tests/test_build_graph.py
```

---

### Task 1: Plugin loads and shows the current scene

Gate: if this fails, stop and revisit the design.

**Files:** Create `src/Guide.Plugin/{Guide.Plugin.csproj,Plugin.cs}`, `Local.props.example`, `.gitignore`, `README.md`

**Interfaces:** Produces `Plugin : BaseUnityPlugin`, GUID `kepa.silksong.guide`; MSBuild properties `GameManagedDir`, `BepInExCoreDir`, `PluginDeployDir`.

- [ ] **Step 1: Player installs prerequisites** (ask first): .NET SDK 8 (`winget install Microsoft.DotNet.SDK.8`), r2modman with a profile containing BepInExPack_Silksong.
- [ ] **Step 2: Player backs up** `%USERPROFILE%\AppData\LocalLow\Team Cherry\Hollow Knight Silksong`.
- [ ] **Step 3:** `git init`, work on branch `feat/prototype`; ignore `bin/`, `obj/`, `Local.props`.
- [ ] **Step 4: Implement `Plugin.OnGUI()`** drawing the active scene name at the top centre; copy the DLL to `PluginDeployDir` after build.
- [ ] **Step 5: Verify build.** `dotnet build src/Guide.Plugin` -> 0 errors.
- [ ] **Step 6: Verify in game (player).** Launch modded from r2modman, load the save: scene name visible; it changes between rooms (e.g. `Tut_01` -> `Tut_02`).
- [ ] **Step 7: Commit** `feat: show current scene from a BepInEx plugin`

### Task 2: Arrow to a visible exit

Gate: proves the game exposes exits with their destination.

**Files:** Create `ExitLocator.cs`, `GameState.cs`, `Overlay.cs`; modify `Plugin.cs`

**Interfaces:** Produces
- `bool GameState.TryGetHeroPosition(out Vector2 position)`
- `string GameState.SceneName`
- `bool ExitLocator.TryFind(string targetScene, Vector2? hint, out Vector2 position)`: scene `TransitionPoint`s whose `targetScene` matches; nearest to `hint` when several.
- `void Overlay.Draw(Vector2? direction, string title, string what, string where)`

- [ ] **Step 1:** Log every `TransitionPoint` (name, `targetScene`, position) on scene change.
- [ ] **Step 2: Implement the three interfaces.** Arrow drawn at screen centre x, health-display height; `direction == null` hides it; no hero hides the whole overlay. For now the target is the first exit found.
- [ ] **Step 3: Verify in game (player).** Log lists real exits; arrow turns while walking around one; nothing is drawn in the title menu; no HUD overlap.
- [ ] **Step 4: Commit** `feat: point a fixed arrow at a room exit`

### Task 3: Graph conversion

**Files:** Create `tools/build_graph.py`, `data/tokens.json`, `data/graph.json`, `data/NOTICE.md`, `tests/test_build_graph.py`

**Interfaces:** Produces `data/graph.json`:
`{"nodes":[{"id","scene","x","y"}], "edges":[{"from","to","exitScene","any":[[ability]]}]}`
`exitScene` is null inside a room; `x`,`y` are the centre of the node bounds or null. `any` is a list of alternatives; `[[]]` means free.
Abilities: `dash, cloak, doubleJump, harpoon, silkSoar, clingGrip, needolin`.

- [ ] **Step 1:** Read upstream `room_graph_logic.py` and `requirement_rules.py` to learn what each token family means. There are 726 tokens; record the families in `data/NOTICE.md`.
- [ ] **Step 2: Write failing tests:** `test_unmapped_token_drops_alternative`, `test_edge_with_no_alternative_is_omitted`, `test_always_token_is_removed_from_clause`, `test_transition_edge_carries_exit_scene` (`Tut_01`/`Tut_02` neighbours from the real data).
- [ ] **Step 3:** `py -m unittest tests/test_build_graph.py` -> FAIL.
- [ ] **Step 4: Implement `convert(room_graph: dict, map_logic: dict, tokens: dict) -> dict`.** Scene from `room_geometry.rooms[].in_game_id`. Skip tricks (pogo, stall, skips) as `never`; map base items to abilities. Print the unmapped tokens by frequency.
- [ ] **Step 5:** Tests -> PASS; generate `data/graph.json`.
- [ ] **Step 6: Commit** `feat: convert randomizer room graph`

### Task 4: Pathfinding core

**Files:** Create `src/Guide.Core/{Guide.Core.csproj,Graph.cs,Pathfinder.cs}`, `tests/Guide.Core.Tests/PathfinderTests.cs`

**Interfaces:** Produces
- `static Graph Graph.Load(string json)`
- `string Graph.NodeAt(string scene, double x, double y, string arrivedNode)`: containing or nearest node of the scene; `arrivedNode` when none has bounds; null for unknown scene.
- `Route Pathfinder.Find(Graph g, string fromNode, string toNode, ISet<string> have)`; null when unreachable.
- `Route { string NextExitScene; string ExitNodeId; }`; `NextExitScene` null when the target is in this room.

- [ ] **Step 1: Write failing tests:** `PicksShortestRoute`, `IgnoresEdgeWithMissingAbility` (returns null, Review Focus 2), `UnknownSceneGivesNoNode` (`Cog_11`, Review Focus 1), `TargetInSameRoomHasNoExit`.
- [ ] **Step 2:** `dotnet test` -> FAIL.
- [ ] **Step 3: Implement** with breadth-first search.
- [ ] **Step 4:** `dotnet test` -> PASS.
- [ ] **Step 5: Commit** `feat: add route finding over the room graph`

### Task 5: Objectives and Act 1 list

**Files:** Create `src/Guide.Core/Objectives.cs`, `data/objectives.json`, `tests/Guide.Core.Tests/ObjectivesTests.cs`

**Interfaces:** Produces
- step: `{"id","what","where","node","done":{"field","equals"},"grants":["token"]}`; `field` is a `PlayerData` member; `grants` are extra abilities held once the step is done (story doors, levers).
- `static ObjectiveList ObjectiveList.Load(string json)`; throws `FormatException`.
- `Step Current(Func<string, object> read, int offset)`; null when all are done. A missing field counts as not done.
- `ISet<string> Abilities(Func<string, object> read)`

- [ ] **Step 1: Write failing tests:** `SkipsStepsAlreadyDone`, `SkipsLaterStepDoneEarly` (Review Focus 3), `OffsetMovesForwardAndBack`, `AllDoneReturnsNull`, `BrokenJsonThrowsFormatException` (Review Focus 5).
- [ ] **Step 2:** `dotnet test` -> FAIL. **Step 3:** implement. **Step 4:** PASS.
- [ ] **Step 5: Write the Act 1 list** from at least two public guides, citing them in `data/NOTICE.md`. Take field names from the game's `PlayerData` (dump them from the plugin once); do not guess them.
- [ ] **Step 6: Add test `EveryStepIsReachableInOrder`:** from `moss-grotto/moss-grotto-center#rock-bottom`, each step's node is reachable with the abilities held at that point. Fix failures in `tokens.json` or `grants`, each with a reason. This is where graph gaps will show; expect iteration.
- [ ] **Step 7: Commit** `feat: add Act 1 objective list`

### Task 6: Put it together

**Files:** Modify `Plugin.cs`, `GameState.cs`, `Overlay.cs`; modify `README.md`

**Interfaces:** Consumes everything above. Produces `object GameState.Read(string field)`.

- [ ] **Step 1:** On scene change, and once per second: current step -> node -> route -> `ExitLocator.TryFind`; arrow direction updates every frame.
- [ ] **Step 2:** Legend states: step text; "Sin ruta conocida" (arrow hidden); "Acto 1 completado"; load error.
- [ ] **Step 3:** Hotkeys, configurable through BepInEx: F6 hide, F7 previous step, F8 next step. The offset resets on game restart. Confirm the game still receives legacy key input.
- [ ] **Step 4:** `dotnet test` -> PASS; `dotnet build` -> 0 errors.
- [ ] **Step 5: Verify in game (player):** follow three consecutive objectives; try each hotkey; break `objectives.json` once and confirm the game still runs.
- [ ] **Step 6: Commit** `feat: guide the player through Act 1`
