# Act 3 objectives

Objective: the guide continues through Act 3 to its final boss.
Why: owner asked for it now, before playing the Act 2 build.
Branch: feat/act3, from feat/act2. Constraints as in act2.md. Acceptance: the Act 3 steps show only in an
Act 3 save, and a test walks them on the map, listing every leg with no known route.

## Order (one source, not played)

Nintendo Life progression and Act 3 guides, read 2026-12-03: Silk Soar in the Abyss, back to Moss Grotto
for a Needolin song, three Old Hearts in any order (a fourth, Conjoined, can replace one), final boss.

A fifth step, the Red Memory, sits between the hearts and the final boss: the map source asks for the
Everbloom to enter the Abyss, and a Nintendo Life boss list names it for Lost Lace.

## Out of scope

- How to unlock Act 3 (wishes, souls, the second ending); the source itself is unsure of the requirements.
- The boss that frees the Bellway at the start: no save field identified.
- Bellway fast travel and 100 %.

## Tasks

- [x] B1 state:act-3 opens with blackThreadWorld; coverage matching ignores Act 3 only events
- [x] B2 Conditions: onlyWhen (Act 3 save), enough (three of four hearts)
- [x] B3 Objectives with texts in es, en, zh; walked route test
- [x] B4 README, results, commit

## Results

- Seven steps, shown only in an Act 3 save; three of the four hearts are enough.
- Core 147 tests and 41 Python tests pass. Plugin compiled, not deployed; nothing played.
- The walked test starts at the Bone Bottom Bellway with a Needolin and two Silk Hearts: all seven have a route.
- Save coverage of levers, walls and fights: 217 of 383 (57 %); it grew by Act 3 events.

## Evidence for what is read from the save

| Reads | Opens | Evidence |
|-------|-------|----------|
| hasSuperJump, hasNeedolinMemoryPowerup | Silk Soar, Elegy of the Deep | Field names found in the game's scenes |
| CollectedHeartFlower, Coral, Hunter, Clover | Pollen, Encrusted, Hunter's, Conjoined Heart | Field names only; matched to the source's heart names by boss and area |
| silkRegenMax | the source's Silk Heart counts | Game code: max silk regeneration and completion count |
| BallowGivenKey | Diving Bell Key | Field name only |
| CompletedRedMemory | Everbloom | Inferred: Moss Grotto reads it, the memory scene sets it; no page read says it gives the Everbloom |

## Known gaps

- No route out of Songclave in Act 3: the Bellway boss and fast travel are not modeled.
- Nothing here was seen in play.

## Review

Owner chose to review 851d678..707b114; the native review refused it (lens_context_budget_exceeded, lineage
review-69a3bdfe0afb9e34). The rebuilt data/graph.json is a single large line. This change is not reviewed.
