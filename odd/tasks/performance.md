# Guide performance

Objective: the half-second refresh stops producing megabytes of garbage. Why: owner asked to optimize.
Branch: feat/act3. Same behavior on screen. Measured on desktop .NET 8, not in game.

Baseline: a route with something pending first: 2.5 ms median, 17 ms worst, 3.5 MB average allocated.
Naming both panel lines: 1.2 ms, 790 KB.

## Tasks

- [x] P1 Reuse the route while area, target and abilities stay the same
- [x] P2 Build the name patterns once

## Results

- Standing in one area: 0.49 ms and 284 KB per refresh down to 0.004 ms and 3 KB (a short route with
  something pending). Long ones, up to 17 ms, are now paid only when area, target or abilities change.
- Naming the two panel lines: 1.2 ms and 790 KB down to 0.002 ms and 2 KB for the same phrases.
- Tests failed first; core 151 pass. Plugin compiled, not deployed, not seen in game.
- Review: medium risk, under budget (165 lines); no native review due.

## Collect modes (2026-12-31)

- Why: each item left is a target of its own, and every one searched the map again from the same place.
  With 65 items, the 64 routes kept were also thrown away on every refresh in "Everything listed".
- [x] P3 One search from the player's area shared by every target (`Reach`), kept for the last 16 questions
- Routes checked identical to the previous version, from one area in five to every item and objective.
- Measured on desktop .NET 8, not in game.
