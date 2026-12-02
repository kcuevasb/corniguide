# silksong-guide

- Objective: BepInEx mod showing an arrow and the next objective for the Act 1 main route.
- Why: the player gets lost and wants to know where to go.
- Spec: `silksong-guide-design.md`. Plan (steps and acceptance criteria): `docs/superpowers/plans/2026-12-02-silksong-guide.md`.
- Constraints: read-only on game state; unknown requirement = blocked; no game binaries committed; installs are done by the player.
- Branch: `feat/prototype`. Route: direct inline. Delivery strategy: ask-on-risk (local only, no remote).

## Tasks
- [ ] T1 Plugin shows the current scene (build needs BepInEx; in-game check by player)
- [ ] T2 Arrow to a visible exit (in-game check by player)
- [ ] T3 Graph conversion (`py -m unittest tests/test_build_graph.py`)
- [ ] T4 Pathfinding core (`dotnet test`)
- [ ] T5 Objectives and Act 1 list
- [ ] T6 Integration

## Progress and evidence
- 2026-12-02: .NET SDK 8.0.428 present; save backup present; r2modman/BepInEx not found.
- Order change: T3 and T4 first, because they can be verified without BepInEx.

## Next step
T3.
