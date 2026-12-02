# KEPA

In-game guide mod for Hollow Knight: Silksong (BepInEx 5). Hornet's needle points the way and a panel says what to do next. The player-facing text is in Spanish.

## Setup
1. Install .NET SDK 8.
2. Install BepInExPack_Silksong into the game folder (or through r2modman), and the mod `silksong_modding/ModMenu` with its dependencies (UnityHelper 1.2.0 or newer, since ModMenu 1.0.0 fails with the 1.0.1 it declares; WavLib, MonoDetour, MonoDetour_BepInEx_5).
3. Back up `%USERPROFILE%\AppData\LocalLow\Team Cherry\Hollow Knight Silksong`.
4. Copy `Local.props.example` to `Local.props` and set the paths.
5. `dotnet build src/Guide.Plugin` builds and copies the plugin.

## Keys
F6 show/hide, F7 previous objective, F8 skip objective, F9 mark the pending boss or lever as done (the guide also notices when you cross what it opened; both last until restart), F10 next panel style. Change them in `BepInEx/config/kepa.silksong.guide.cfg`.

## Settings
In game: Options > Mods > KEPA. The same settings are in the file above: `Enabled` turns the guide off, `PanelStyle` is `Deseo` (default), `Discreto` or `Estandarte`.

The art in `art/` is drawn by `py tools/make_art.py` (needs Pillow). No game images or fonts are used. The title-screen head is a fan-drawn homage to Cornifer, a Team Cherry character.

## Known gaps
- No known route across one Blasted Steps ledge before Last Judge.
- Step order and save field names for the bell shrines are not verified in game.

## Tests
- `dotnet test tests/Guide.Core.Tests`
- `py -m unittest tests/test_build_graph.py`
- `py -m unittest tests/test_make_art.py`

## Uninstalling BepInEx (manual install)
Delete `winhttp.dll`, `doorstop_config.ini`, `.doorstop_version`, `steam_appid.txt` and the `BepInEx` folder from the game folder.
