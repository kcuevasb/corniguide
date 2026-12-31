<p align="center">
  <img src="docs/banner.png" alt="Shakraguide: Shakra's head and Hornet's needle trailing red silk" width="100%">
</p>

<p align="center">
  <b>An in-game guide for Hollow Knight: Silksong.</b><br>
  Hornet's needle points the way. A panel tells you what comes next.
</p>

<p align="center"><i>PC (Steam) · BepInEx 5 · Acts 1 to 3 · Español · English · 中文</i></p>

<p align="center">
  <b>60 % of the map's levers, walls and fights</b> are read from your save.<br>
  <a href="#help-complete-the-mod">Help raise it: send your game report.</a>
</p>

---

## What you see

- **The needle**, at the top of the screen, points along the way you can actually walk, door by door.
- **Your arrow.** Hornet's needle, which changes as you improve yours, or the game's mouse cursor: *Options > Mods > Shakraguide*.
- **The objective panel**, at the top of the right third, says what to do and where.
- **Nothing else when the game hides your health**: dialogues and cutscenes stay clean.

If a boss, fight or lever stands in the way, the panel sends you there first.

It starts from wherever your save is: it reads the objectives and abilities you already have, and most levers, walls and fights you already dealt with.

<p align="center">
  <img src="art/emblem_boss.png" width="56" alt="Boss emblem">
  &nbsp;&nbsp;
  <img src="art/emblem_bell.png" width="56" alt="Bell emblem">
  &nbsp;&nbsp;
  <img src="art/emblem_ability.png" width="56" alt="Ability emblem">
  &nbsp;&nbsp;
  <img src="art/emblem_lever.png" width="56" alt="Lever emblem">
  &nbsp;&nbsp;
  <img src="art/emblem_lock.png" width="56" alt="Lock emblem">
  <br>
  <sub>Boss · Bell · Ability · Lever · Lock</sub>
</p>

Shakraguide only reads the game state. It never writes your save or changes how the game plays.

## Install

**You need**

| What | Notes |
|------|-------|
| Hollow Knight: Silksong | PC, Steam |
| BepInExPack_Silksong | Installed into the game folder |
| `silksong_modding/ModMenu` | With its dependencies: UnityHelper, WavLib, MonoDetour, MonoDetour_BepInEx_5 |

> **UnityHelper must be 1.2.0 or newer.** ModMenu 1.0.0 declares 1.0.1, but fails with it.

**Steps**

1. Back up your saves: `%USERPROFILE%\AppData\LocalLow\Team Cherry\Hollow Knight Silksong`
2. Download `Shakraguide-<version>.zip` from [Releases](https://github.com/kcuevasb/corniguide/releases/latest).
3. Unzip it into the game folder, the one holding the `BepInEx` folder.
4. Start the game. The Shakraguide mark appears on the title screen, beside Team Cherry's.

### Build from source

Needs the [.NET SDK 8](https://dotnet.microsoft.com/download/dotnet/8.0). The build looks for ModMenu at `BepInEx/plugins/silksong_modding-ModMenu/` inside the game folder.

Clone this repository, copy `Local.props.example` to `Local.props`, set `GameDir`, and build. This also copies the mod into the game:

```powershell
dotnet build src/Guide.Plugin
```

## Languages

One download holds Spanish, English and Simplified Chinese. The guide follows the game's language, and shows English for any other. To override it: **Options > Mods > Shakraguide > Language**.

When the guide and the game share a language, boss, ability and area names are the game's own. Otherwise they stay in English.

## Controls

| Key | Does |
|-----|------|
| `F6` | Show or hide the guide |
| `F7` | Go back one objective |
| `F8` | Skip the current objective |
| `F9` | Mark the pending boss or lever as done |
| `F10` | Next panel style |
| `F11` | Go another way round a fight, or go back to it |

`F7`, `F8`, `F9` and `F11` work while the panel is on screen. What you tell the guide with them is forgotten when you return to the title screen.

**A fight that keeps beating you:** after 5 deaths in the room of the boss or arena the guide is waiting for, and only when the map knows a way that does not need it, the panel offers `F11`. Nothing changes until you press it. The mod keeps the count of deaths for each save slot in `BepInEx/config/kepa.silksong.guide.deaths.json`; your save is never written.

Change the keys in `BepInEx/config/kepa.silksong.guide.cfg`.

## Settings

In game: **Options > Mods > Shakraguide**. You can turn the guide off, pick its language, pick what it takes you to and pick the panel style.

**Route**

| Route | The needle goes to |
|-------|--------------------|
| Story only (default) | The next story objective |
| Only masks | The nearest mask shard your save does not have, among those you can reach with what you can do now |
| Only spools | The same, for silk spool fragments |
| Only tools | The same, for tools lying in the world |
| Everything listed | The nearest of all three |
| Only fish | No needle: a panel with how many of the 60 fish you have caught and the ones you lack |

In "Only masks" the panel says how many rooms are left to cross ("Mask shard · 3 rooms"), counting down as you go, and in the room that holds the shard a pulsing white dot sits on it. The count is rooms of the map, not steps.

**What is listed:** the 14 mask shards, 13 spool fragments and 31 tools that lie in the world, plus shop goods and rewards the save remembers on its own: the mask shards from Pebb's shop (also Grindle's in act 3) and the Sprintmaster race, and the spool fragments from Grindle's, Frey's (Bellhart) and Jubilana's (Songclave) shops, the flea caravan's leader (Blasted Steps) and Sherma (Whiteward). The last four are only targets once the game offers them; until then they count as missing. Masks and spool fragments are objects the game saves on its own; tools are read from the game's own list of tools owned, so a tool counts as taken however you got it. **What is not:** mask shards of the other shops, other rewards from quests, crests (no object in the world stands for them) and two rooms the map does not have yet. With a route chosen the play report says how many of each kind it read as taken.

| Style | Look |
|-------|------|
| `Deseo` (default) | Dark card framed by two flourishes |
| `Discreto` | Text only, with one ornament |
| `Estandarte` | A hanging banner |

## What it covers

| Act | Objectives |
|-----|------------|
| 1 | Fifteen, from Moss Mother to the Last Judge |
| 2 | Nine, from Songclave to the final boss. Built from the game's files and a progression guide, not yet played with the mod |
| 3 | Seven, from Silk Soar to the last boss. Same sources, not yet played with the mod |

A save already in a later act is not sent back to earlier fights or bells. Act 3 objectives only show once the save is in Act 3. How to unlock Act 3 and a 100 % route are not built yet.

**Before Moorwing** the guide takes you to the Reaper Crest first, when the way to its chapel is open. Once you leave the chapel with the crest you respawn at its door, two rooms from the boss, until you rest at a bench. If the fight inside the chapel beats you again and again, the panel offers to skip it.

**Known gaps**

- No known route across one Blasted Steps ledge before the Last Judge.
- No known route to the Clawline room, nor always from the Faydown Cloak to the Whispering Vaults.
- At the start of Act 3 there is no known route out of Songclave: the guide does not cover the Bellway. Travel by Bellway and it picks up from there.
- In Act 3 the guide takes the Everbloom as yours once the Red Memory is complete. This was read from the game's files, not seen in play.
- The save fields for the bell shrines are not yet verified in game. If a step stays after you finish it, press `F8`.
- Levers, walls, locks and fights already done are read from your save, but not all of them can be told apart: about six in ten are. Press `F9` when the guide asks for one you already did.
- Areas are rough rectangles, so the needle can be off in tight spots.

## Help complete the mod

Play as usual, then send the report Shakraguide writes about your session. It shows where the guide got it wrong, and which things it failed to see as done. Needs a release newer than 0.10.0.

1. **Play.** When the guide asks for something you already did, press `F9`: that is the most useful clue of all.
2. **Close the game.**
3. **Find the game folder:** in Steam, right-click Hollow Knight: Silksong > **Manage** > **Browse local files**.
4. **Find the report:** open `BepInEx`, then `plugins`, then `SilksongGuide`. The file is `shakraguide-report.log`.
5. **Send it:** open a [game report](https://github.com/kcuevasb/corniguide/issues/new?template=game-report.yml), drag the file into the box and submit. You need a free GitHub account.

That file is always your last session. The 10 before it are kept in the `reports` folder beside it, named by the date and time each one ended.

**What it holds:** the mod and game language, the rooms and positions you passed through, what the panel asked, what was read as done, your deaths at a pending fight and the keys `F7`, `F8`, `F9` and `F11`. No folder paths, user names or other mods. Nothing is sent unless you attach it yourself, and issues are public.

## Uninstall

Delete `BepInEx/plugins/SilksongGuide`.

To remove BepInEx itself (manual install), also delete `winhttp.dll`, `doorstop_config.ini`, `.doorstop_version`, `steam_appid.txt` and the `BepInEx` folder from the game folder.

## Development

| Path | Holds |
|------|-------|
| `src/Guide.Core` | Route finding and objectives, no game dependency |
| `src/Guide.Plugin` | The BepInEx plugin: needle, panel, menu, title mark |
| `data/` | Map graph and objective list |
| `tools/` | Builds the graph and the table of saved objects, draws the art |

```powershell
dotnet test tests/Guide.Core.Tests
```

```powershell
py -m unittest tests/test_build_graph.py tests/test_make_art.py tests/test_map_save_events.py tests/test_package.py tests/test_readme.py
```

```powershell
py tools/make_art.py
```

The last one redraws `art/` and the banner (needs Pillow).

The fish count reads the save's inventory of collected things, where each fish caught is an item named "Reelbug ...". The 60 fish come from the game's item definitions (`data/fish.json`, ids and text keys only: the names are read from the game in its own language). A fish handed in to the fisher's board leaves the inventory, so the board's record of handed-in fish is read too. Only the fish you can try for are counted: the lava and lifeblood fish join the count once the save says you have that lure (so it grows in steps, not 60 from the start). The lifeblood lure is read from the save's "locket lure" flag, the only other lure it has: an inference, not checked in play. Each fish has a region in the game's own data, with the hint the fisher gives about where it lives; the panel groups the fish you lack by those regions and shows the hint in the game's language. The panel lists the regions that still hold fish you lack, from a fan guide (zone names as it gives them, in English; several entries rest on one source). There is no needle for fish: the guide's map has no rooms for the new zones.

`data/collectibles.json` lists what lies in the world: dump the pickups too with `python tools/dump_pickups.py <same folder> pickups.json`, then `py tools/build_collectibles.py saved_objects.json pickups.json`.

`data/save_events.json` says which saved objects stand for each lever, wall or fight. To rebuild it after a game update, install [UnityPy](https://pypi.org/project/UnityPy/) 1.25.4 in a virtual environment, dump the objects from your own game, and match them:

```powershell
python tools/dump_saved_objects.py "<game>/Hollow Knight Silksong_Data/StreamingAssets/aa/StandaloneWindows64" saved_objects.json
```

```powershell
py tools/map_save_events.py saved_objects.json
```

To build the downloadable zip into `dist/`:

```powershell
py tools/package.py
```

## Credits

- Map data derived from [silksong-archipelago-randomizer](https://github.com/Batatvideogames/silksong-archipelago-randomizer) (MIT, Moriko). See [data/NOTICE.md](data/NOTICE.md).
- The head with the long antennae is a fan-drawn homage to Shakra.
- All art here is the mod's own; no game images or fonts are included.

Shakraguide is a fan project. It is not affiliated with or endorsed by Team Cherry.
