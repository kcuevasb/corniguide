# Collect modes: mask shards first

**Objective:** besides the story, the guide can take the player to what is still missing of one kind
of collectible. First kind: mask shards. Later: spool fragments, crests, tools, and a "100 %" mode.

**Why (owner, 2026-12-12):** finished the game with 18 of 20 mask shards and does not want to look
them up one by one. The menu should offer "story", "only masks", and later the other kinds.

## Design

- Menu row "Route" gets a second value, "Only masks". Story stays the default.
- In that mode the needle goes to the nearest mask shard not yet taken that the map can reach with
  what the player can do now. "Nearest" is the fewest steps of the route.
- A shard counts as taken when the save remembers its object (the game keeps one per shard, named
  "Heart Piece", in its room).
- Nothing else changes: the story objectives and their keys stay as they are.

## Facts checked (dump of the game's rooms, 2026-12-12)

- The game has 14 "Heart Piece" objects in the world, each saved on its own.
- The map's own mask entries cover 8 of those rooms; the other 6 (Crawl_02, Dock_08, Shadow_13,
  Slab_17, Song_09, Wisp_07) exist as rooms in the map but hold no shard.
- The other shards come from shops, a race and a quest: they have no world object, so they cannot
  be pointed at one by one. Not included in this step.
- Not seen in play yet: that the save key is room name plus "Heart Piece" (it is for levers).

## Calls made by the assistant (owner can change them)

- Own list `data/collectibles.json`, built by a tool from the dump and the map, instead of adding
  events to `graph.json`: the pipeline that builds the map stays untouched.
- Reuses the "ability" emblem: no new drawing without the owner's sketch approval.
- Unreachable shards (an ability missing) are skipped, not shown as blocked.

## Tasks

- [x] C1 Data: tool and `data/collectibles.json` for the 14 world shards. Test first. (4c598f4)
- [x] C2 Core: load the list, pick the nearest pending shard, guide to it. Test first.
- [x] C3 Plugin: route setting, menu row, texts in es/en/zh.
- [x] C4 README, packaging, all tests, build, commit. Install on the owner's word: pending.

## Evidence

- Tests seen failing before the code; 218 C# and 61 Python pass; the plugin compiles with 0 warnings.
- Not installed, not seen in play.
- Route: inline.

## Follow-up asked by the owner (2026-12-12)

- Panel shows the rooms left to cross, counting down; a dot marks the shard in its own room.
- Rooms, not steps: the map has no distances between rooms. Dot is drawn in code, no picture.
- Marking on the game's own map screen: not done; its pins live in the save, which the mod never writes.
- Tests seen failing first; 220 C# and 61 Python pass; compiles with 0 warnings. Not installed.

## Rest of the collectibles (owner, 2026-12-12: "hazlo con el resto")

- Spool fragments: 13 `Silk Spool` saved objects. Tools: 28 of the 38 pickups that give a tool, found
  by reading each pickup's item definition (new `tools/dump_pickups.py`).
- Crests ("blasones"): no object in the world; rewards from quests. Not listed.
- Two tool rooms (bay_cave_10, bay_fort_11) are not on the map; tools whose pickup name is shared
  with another object in the room are left out (cannot be told apart in the save).
- Menu: only masks, only spools, only tools, everything listed.
- Tests seen failing first; 227 C# and 67 Python pass; compiles with 0 warnings. Not installed.
- Play report showed tools 0 of 28 read as taken: tool pickups are not saved as room objects.
  Tools are now read from `PlayerData.GetToolData(name).IsUnlocked` (saved as `["@tool", name]`);
  31 tools, none dropped for sharing a pickup name. Masks 14/14 and spools 12/13 matched the save.

## Shops and flags (owner, 2026-12-12: "haz las tiendas primero")

- The save keeps purchases and rewards as yes/no flags on PlayerData (`PurchasedBonebottomHeartPiece`,
  `purchasedGrindleSpoolPiece`, `tookGreymoor17Spool`, ...), saved as `["@flag", name]`.
- Listed only where the map gives a reliable place: Pebb (mask), Grindle (spool).
- Greymoor_17 (spool) was listed until 2026-12-31: the flag exists, but the room file holds no
  "Silk Spool" object, so the guide sent the player to a fragment that is not there.
- Added 2026-12-31, each with its room and its condition read from the game's files: Frey's and Jubilana's
  shops, the flea caravan leader and Sherma. `needs` holds the condition: until it is met the item counts
  as missing but is no target. The 18 spool fragments of the game are all listed.
- NOT listed, room unverified: `PurchasedBelltownShellFragment`, `MerchantEnclaveShellFragment`,
  `BoneBottomShellFrag1`, `pilgrimQuestSpoolCollected`.
- Game says 20 mask shards and 18 spool fragments; listed 16 and 18 now.

## From the play report of 2026-12-31

- "No known route" to the Last Judge: one climb in Coral_02 asked for abilities found after the Citadel.
  Opened for cling grip + cloak + dash. Deduced, not seen in play: check it in the next report.
- Atla's power lever and having reached Bone Bottom are now read from the save.
- On ledges the map has no way off, the guide goes on from the area that leads there.
- Second report that day: two won fights in Hunter's March were still asked for. The one by the map shop
  (`ant04_battleCompleted`) and the Chapel of the Beast boss (`defeatedBoneFlyerGiant`) have flags of their own.

## Reaper Crest before Moorwing (owner, 2026-12-31)

- Leaving the chapel with the crest moves the respawn point to its door until a bench is used. Read in the
  game's files (`chapel_door_control` in Greymoor_20b) and seen in the owner's report of 2026-12-30: each
  death to Moorwing put them back at that door, two rooms from the fight.
- `detours` in `data/objectives.json`: what to do before a given fight, and the area that must be open.
- No detour once the boss is beaten or the caravan took its place, down in the arena with no open way back,
  or when the save does not say whether the chapel is closed.
- Not seen in play yet with the mod: check it in the next report of a save before Moorwing.

## Fish (owner, 2026-12-12: "cuéntalos")

- The save keeps each fish caught as an inventory item "Reelbug <name>" (5 species, 7 fish seen in play).
  The game defines 60 fish items, as the fan guide says. `data/fish.json` holds ids and text keys only.
- New route "Only fish": a panel with the count and the missing ones, no needle (no places yet).
- A handed-in fish leaves the inventory and is kept in the board record (`ReelbugsDeposited`, `IsDeposited`), which is read too (seen in the owner's report, 2026-12-13).
- Next: tie each id to its place using the names in the play report line `fish names:`.

## Not included

Spool fragments, crests, tools, "100 %", shard sources without a world object.
