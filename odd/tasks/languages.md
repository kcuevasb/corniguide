# Guide languages (es, en, zh)

Objective: one download; the guide follows the game's language, with a menu override.
Why: others should be able to play it in their language.
Constraints: no game text or fonts committed; fallback is English; Chinese is Simplified.
Route: inline (user did not ask for delegation).

- [x] L1 Core phrases and objective translations, test first (88 core tests)
- [x] L2 Language setting, menu labels, Chinese-capable font (builds; not checked in game)
- [x] L3 README, version 0.8.0
- [x] L4 Official proper names read from the game at run time (only keys committed; 96 core tests)

Next step: check in game with the game set to Chinese; then release 0.8.0.
