using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using BepInEx;
using BepInEx.Configuration;
using Guide.Core;
using Silksong.ModMenu.Plugin;
using Silksong.ModMenu.Screens;
using UnityEngine;

namespace Guide.Plugin
{
    [BepInPlugin("kepa.silksong.guide", "Shakraguide", "0.11.1")]
    [BepInDependency("org.silksong-modding.modmenu")]
    public class Plugin : BaseUnityPlugin, IModMenuCustomMenu
    {
        private readonly SettingsMenu settings = new SettingsMenu();
        private Overlay overlay;
        private Needle needle, sample;
        private TitleMark titleMark;
        private readonly HashSet<string> markedDone = new HashSet<string>();
        private ConfigEntry<KeyCode> hideKey, previousKey, nextKey, doneKey, styleKey, wayKey;
        private ConfigEntry<bool> enabledEntry;
        private ConfigEntry<PanelStyle> panelStyle;
        private ConfigEntry<GuideLanguage> language;
        private ConfigEntry<ArrowStyle> arrowStyle;
        private ConfigEntry<RouteMode> routeMode;
        private RouteMode shownMode;
        private Collectables collectables;
        private Vector2? lastHero;
        private Vector2 heroVelocity;
        private Graph graph;
        private ObjectiveList objectives;
        private Task<(Graph Graph, ObjectiveList Objectives, SaveEvents Events, string TableError, long Milliseconds,
            Collectables Collectables, string CollectablesError)> loading;
        private SaveEvents saveEvents;
        private Passages passages;
        private readonly WorldState world = new WorldState();
        private readonly HashSet<string> done = new HashSet<string>();
        private int savedCount = -1;
        private PlayReport play;
        private readonly HashSet<string> readDone = new HashSet<string>();
        private ISet<string> have;
        private bool timedRoute;
        private Guidance guidance;
        private Vector2? target;
        private string scene, node, loadError, lastReport;
        private Vector2 reportedAt, locatedAt;
        private bool hidden, hudVisible = true;
        private readonly StepCursor cursor = new StepCursor();
        private readonly RouteCache routes = new RouteCache();
        private float nextRefresh;
        private FightRecord deaths;
        private string deathsPath;
        private bool dead, fishingLogged;
        private FishList fish;
        private float nextFishRead;
        private string fishTask = "", fishPlace = "";
        // Fights the player chose to go round; forgotten at the title screen.
        private readonly HashSet<string> avoided = new HashSet<string>();

        // ModMenu lists these under Options > Mods.
        public string ModMenuName() => "Shakraguide";

        public AbstractMenuScreen BuildCustomMenu() => settings.Build(enabledEntry, panelStyle, language, arrowStyle, routeMode, Words);

        private Texts Words => Texts.For(language.Value, GameState.LanguageCode);

        private string Named(string text) =>
            Names.Localise(text, Words, GameState.LanguageCode, GameState.GameText);

        private void Awake()
        {
            hideKey = Config.Bind("Keys", "Hide", KeyCode.F6, "Show or hide the guide");
            previousKey = Config.Bind("Keys", "PreviousStep", KeyCode.F7, "Go back one objective");
            nextKey = Config.Bind("Keys", "NextStep", KeyCode.F8, "Skip one objective");
            doneKey = Config.Bind("Keys", "MarkDone", KeyCode.F9, "I already did the pending boss or lever");
            styleKey = Config.Bind("Keys", "NextStyle", KeyCode.F10, "Change the panel style");
            wayKey = Config.Bind("Keys", "OtherWay", KeyCode.F11,
                "Go another way round a fight that keeps beating you, or go back to it");
            deathsPath = Path.Combine(Paths.ConfigPath, "kepa.silksong.guide.deaths.json");
            deaths = LoadDeaths(deathsPath);
            enabledEntry = Config.Bind("General", "Enabled", true, "Show the guide");
            routeMode = Config.Bind("General", "Route", RouteMode.Story,
                "What the guide takes you to: Story, Masks, Spools or Tools for what you still lack of one kind, or All");
            panelStyle = Config.Bind("Look", "PanelStyle", PanelStyle.Deseo, "Look of the objective panel");
            language = Config.Bind("Look", "Language", GuideLanguage.Auto, "Auto follows the game's language");
            arrowStyle = Config.Bind("Look", "Arrow", ArrowStyle.Weapon,
                "What points the way: Weapon (the needle, as improved as yours) or Cursor");
            var art = new Art(Path.Combine(Path.GetDirectoryName(Info.Location), "art"), Logger);
            overlay = new Overlay(art);
            needle = new Needle(art);
            // Under the menu rows, where the panel sample goes too.
            sample = new Needle(art, 0.72f, 2);
            titleMark = new TitleMark(art, Info.Metadata.Version.ToString(), Logger);
            // What the title screen and the first panel need, made now while the game still
            // shows its splash, so neither stalls the menu when it appears.
            var warm = Stopwatch.StartNew();
            art.Get("logo");
            var fonts = Fonts.Title != null && Fonts.Serif != null;
            Logger.LogInfo("Fonts and title art ready in " + warm.ElapsedMilliseconds + " ms (" + fonts + ")");
            play = OpenReport(Path.Combine(Path.GetDirectoryName(Info.Location), "shakraguide-report.log"));
            passages = LoadPassages(Path.Combine(Path.GetDirectoryName(Info.Location), "passages.json"));
            fish = LoadFish(Path.Combine(Path.GetDirectoryName(Info.Location), "fish.json"));
            // The map is large: read it off the main thread so the game does not stall.
            var folder = Path.GetDirectoryName(Info.Location);
            loading = Task.Run(() => Load(folder));
        }

        /// <summary>How many reports of earlier sessions stay in the "reports" folder.</summary>
        private const int KeptReports = 10;

        /// <summary>
        /// A fresh file each time the game starts, which the player may send in to help
        /// complete the map. It holds only what the guide saw and said.
        /// </summary>
        private PlayReport OpenReport(string path)
        {
            // Failing to keep the old one must not cost the new one.
            try { ReportHistory.Keep(path, KeptReports); }
            catch (System.Exception failure) when (failure is IOException || failure is System.UnauthorizedAccessException)
            {
                Logger.LogWarning("Cannot keep the last play report: " + failure.Message);
            }

            try
            {
                var file = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read);
                return new PlayReport(new StreamWriter(file) { AutoFlush = true }, 20000);
            }
            catch (System.Exception failure) when (failure is IOException || failure is System.UnauthorizedAccessException)
            {
                Logger.LogWarning("Cannot write the play report: " + failure.Message);
                return null;
            }
        }

        private string Describe(string eventId) =>
            graph.Events.FirstOrDefault(e => e.Id == eventId)?.Label + " (" + eventId + ")";

        /// <summary>The table only adds what is already done: without it the guide still works.</summary>
        private static SaveEvents LoadSaveEvents(string path, out string error)
        {
            error = null;
            try { return SaveEvents.Load(File.ReadAllText(path)); }
            catch (System.Exception failure) when (failure is IOException || failure is System.FormatException)
            {
                error = failure.Message;
                return SaveEvents.Load("{}");
            }
        }

        /// <summary>Without the hand-written turns the needle just aims at the exit.</summary>
        private Passages LoadPassages(string path)
        {
            try { return Passages.Load(File.ReadAllText(path)); }
            catch (System.Exception failure) when (failure is IOException || failure is System.FormatException)
            {
                Logger.LogWarning("Cannot read the room passages: " + failure.Message);
                return Passages.Empty;
            }
        }

        /// <summary>Without the list the fish count is off and the rest works.</summary>
        private FishList LoadFish(string path)
        {
            try { return FishList.Load(File.ReadAllText(path)); }
            catch (System.Exception failure) when (failure is IOException || failure is System.FormatException)
            {
                Logger.LogWarning("Cannot read the fish list: " + failure.Message);
                return null;
            }
        }

        /// <summary>
        /// Which lures Hornet has: the plain one always, the others when the save says so. The
        /// lifeblood lure is the save's only other lure flag ("locket"): an inference, not checked.
        /// </summary>
        private static bool OwnsLure(string lure) =>
            lure == "lava" ? GameState.FlagSet("hasLavaLure")
            : lure == "lifeblood" ? GameState.FlagSet("HasLocketLure")
            : true;

        /// <summary>
        /// What to call a fish's region: the hint the game itself gives about where it lives, in
        /// the game's language, or else the zone's name.
        /// </summary>
        private string RegionLabel(FishEntry fish) =>
            FishList.CleanHint(fish.HintKey != "" ? GameState.GameText(fish.HintSheet, fish.HintKey) : null) is string hint && hint != ""
                ? hint : ZoneName(fish.Zone);

        /// <summary>A zone's name in the game's own words when it is set to the guide's language.</summary>
        private string ZoneName(string zone) =>
            Names.Localise(zone, Words, GameState.LanguageCode, GameState.GameText);

        /// <summary>A fish's name as the game spells it in the language it is set to.</summary>
        private static string FishName(FishEntry fish) =>
            GameState.GameText(fish.Sheet, fish.Key) ?? fish.Id.Replace("Reelbug ", "");

        /// <summary>The fish panel's text, refreshed about once a second while that route is chosen.</summary>
        private void UpdateFish()
        {
            if (fish == null || routeMode.Value != RouteMode.Fish || Time.unscaledTime < nextFishRead) return;
            nextFishRead = Time.unscaledTime + 1;
            var held = GameState.HeldItems();
            var count = fish.Count(held.Contains, OwnsLure);
            fishTask = string.Format(Words.FishCount, count.Caught, count.Total);
            fishPlace = count.Missing.Count == 0 ? Words.FishAll : Words.FishMissingByZone(count, 2, RegionLabel);
        }

        /// <summary>Without the record the count of deaths just starts again.</summary>
        private FightRecord LoadDeaths(string path)
        {
            try { return File.Exists(path) ? FightRecord.Load(File.ReadAllText(path)) : FightRecord.Empty(); }
            catch (System.Exception failure) when (failure is IOException
                || failure is System.UnauthorizedAccessException || failure is System.FormatException)
            {
                Logger.LogWarning("Cannot read the count of deaths: " + failure.Message);
                return FightRecord.Empty();
            }
        }

        /// <summary>What to take the player to; null for the story, or when the list could not be read.</summary>
        private Collect Collecting()
        {
            if (routeMode.Value == RouteMode.Story || routeMode.Value == RouteMode.Fish || collectables == null) return null;
            var taken = Collectables.Route(world.IsSet, GameState.ToolOwned, GameState.FlagSet, GameState.QuestDone,
                GameState.Read);
            switch (routeMode.Value)
            {
                case RouteMode.Masks: return new Collect(collectables, taken, Collectables.Masks_);
                case RouteMode.Spools: return new Collect(collectables, taken, Collectables.Spools_);
                case RouteMode.Tools: return new Collect(collectables, taken, Collectables.Tools_);
                default: return new Collect(collectables, taken);
            }
        }

        private static int Slot => GameState.Read("profileID") is int slot ? slot : 0;

        /// <summary>Counts a death in the room of the fight the guide is waiting for.</summary>
        private void WatchDeaths()
        {
            var now = GameState.HeroDead;
            var died = now && !dead;
            dead = now;
            if (!died || guidance == null || !Navigator.FightHere(graph, guidance.PendingEventId, scene)) return;
            var count = deaths.Add(Slot, guidance.PendingEventId);
            play?.Add("died at: " + Describe(guidance.PendingEventId) + ", " + count + " so far");
            nextRefresh = 0;
            try { File.WriteAllText(deathsPath, deaths.ToJson()); }
            catch (System.Exception failure) when (failure is IOException || failure is System.UnauthorizedAccessException)
            {
                Logger.LogWarning("Cannot keep the count of deaths: " + failure.Message);
            }
        }

        /// <summary>Without the list the collecting modes are off and the story still works.</summary>
        private static Collectables LoadCollectables(string path, out string error)
        {
            error = null;
            try { return Collectables.Load(File.ReadAllText(path)); }
            catch (System.Exception failure) when (failure is IOException || failure is System.FormatException)
            {
                error = failure.Message;
                return null;
            }
        }

        private static (Graph, ObjectiveList, SaveEvents, string, long, Collectables, string) Load(string folder)
        {
            var watch = Stopwatch.StartNew();
            var map = Graph.Load(File.ReadAllText(Path.Combine(folder, "graph.json")));
            var list = ObjectiveList.Load(File.ReadAllText(Path.Combine(folder, "objectives.json")));
            var events = LoadSaveEvents(Path.Combine(folder, "save_events.json"), out var tableError);
            var items = LoadCollectables(Path.Combine(folder, "collectibles.json"), out var itemsError);
            // One throwaway route, so the first real one does not pay for compiling the code.
            Navigator.Compute(map, list, field => null, 0, "Tut_01", 0, 0, null, new HashSet<string>());
            return (map, list, events, tableError, watch.ElapsedMilliseconds, items, itemsError);
        }

        /// <summary>True once the data is in; false while it loads or if it cannot.</summary>
        private bool Loaded()
        {
            if (graph != null) return true;
            if (loadError != null || !loading.IsCompleted) return false;
            if (loading.IsFaulted)
            {
                var error = loading.Exception.GetBaseException();
                loadError = error.Message;
                Logger.LogError("Cannot load the guide data: " + error);
                return false;
            }

            (graph, objectives, saveEvents, _, _, collectables, _) = loading.Result;
            if (loading.Result.CollectablesError != null)
                Logger.LogWarning("Cannot read the collectibles, so only the story route works: "
                    + loading.Result.CollectablesError);
            if (loading.Result.TableError != null)
                Logger.LogWarning("Cannot read what is already done from the save: " + loading.Result.TableError);
            Logger.LogInfo("Shakraguide loaded: " + objectives.Steps.Count + " objectives, in "
                + loading.Result.Milliseconds + " ms off the main thread");
            play?.Add("Shakraguide " + Info.Metadata.Version + " | game language " + GameState.LanguageCode
                + " | guide " + Words.Code);
            return true;
        }

        private void Update()
        {
            titleMark.Keep(GameState.SceneName);

            if (Input.GetKeyDown(hideKey.Value)) hidden = !hidden;
            if (GameState.HudVisible != hudVisible)
            {
                hudVisible = !hudVisible;
                Logger.LogDebug("Health display " + (hudVisible ? "shown" : "hidden"));
            }

            // Step keys only act on a panel the player can see.
            if (guidance != null && !hidden && enabledEntry.Value && hudVisible
                && GameState.TryGetHeroPosition(out _)) StepKeys();

            if (Input.GetKeyDown(styleKey.Value))
                panelStyle.Value = (PanelStyle)(((int)panelStyle.Value + 1) % 3);

            if (settings.ChoosingArrow) AnimateSample();

            if (!Loaded()) return;
            var current = GameState.SceneName;
            if (current != scene)
            {
                node = Navigator.Arrival(graph, node, current);
                scene = current;
                guidance = null;
                lastHero = null;
                nextRefresh = 0;
                world.Forget();
                // Back at the title another save may be loaded.
                if (current.StartsWith("Menu")) Forget();
            }
            // Before looking for Hornet: she may be hidden once dead.
            WatchDeaths();
            LogFishing(current);
            UpdateFish();
            if (!Navigator.Guides(graph, current)) return;
            if (!GameState.TryGetHeroPosition(out var hero)) return;

            // What Hornet can do changes rarely; the half-second refresh is soon enough.
            var due = have == null || Time.unscaledTime >= nextRefresh;
            if (due)
            {
                ReadWorld();
                have = objectives.Abilities(GameState.Read);
                have.UnionWith(done);
            }

            // Standing still cannot change the area between refreshes.
            if (due || hero != locatedAt)
            {
                locatedAt = hero;
                var area = graph.NodeAt(current, hero.x, hero.y, node, have);
                if (area != node)
                {
                    node = area;
                    nextRefresh = 0;
                }
            }

            if (routeMode.Value != shownMode)
            {
                shownMode = routeMode.Value;
                play?.Add("route mode: " + shownMode);
                // What the save says is taken, so a wrong key can be traced from the report.
                if (routeMode.Value == RouteMode.Fish && fish != null)
                {
                    var count = fish.Count(GameState.HeldItems().Contains, OwnsLure);
                    play?.Add("fish: " + count.Caught + " of " + count.Total + " you can try for, read as caught");
                }

                if (Collecting() != null)
                    foreach (var count in Collecting().Counts())
                        play?.Add("collectibles " + count.Key + ": " + count.Value.Taken + " of " + count.Value.Total
                            + " read as taken");
                nextRefresh = 0;
            }

            // Exits move into place a moment after the scene does, so keep looking.
            if (Time.unscaledTime >= nextRefresh)
            {
                nextRefresh = Time.unscaledTime + 0.5f;
                Refresh(hero);
            }

            Animate(hero);
        }

        private void Animate(Vector2 hero)
        {
            var dt = Time.unscaledDeltaTime;
            if (dt <= 0) return;
            // Smoothed, and capped so a teleport does not whip the silk around.
            var moved = lastHero.HasValue ? Vector2.ClampMagnitude((hero - lastHero.Value) / dt, 30) : Vector2.zero;
            heroVelocity = Vector2.Lerp(heroVelocity, moved, Mathf.Min(1, dt * 10));
            lastHero = hero;
            var direction = guidance != null && target.HasValue ? target.Value - hero : (Vector2?)null;
            // The drawing follows the needle as the save has it.
            needle.Animate(direction, heroVelocity, dt, arrowStyle.Value, Arrow.Level(GameState.Read("nailUpgrades")));
        }

        /// <summary>The arrow as chosen, lying still under the menu rows.</summary>
        private void AnimateSample()
        {
            var dt = Time.unscaledDeltaTime;
            if (dt <= 0) return;
            var style = arrowStyle.Value;
            var radians = Arrow.SampleHeading(style) * Mathf.Deg2Rad;
            // A screen heading runs clockwise; the direction the arrow takes has y pointing up.
            var direction = new Vector2(Mathf.Cos(radians), -Mathf.Sin(radians));
            sample.Animate(direction, Vector2.zero, dt, style, Arrow.Level(GameState.Read("nailUpgrades")));
        }

        private void StepKeys()
        {
            if (Input.GetKeyDown(previousKey.Value))
            {
                play?.Add("player went back from: " + guidance.What);
                cursor.Back(objectives, GameState.Read);
                nextRefresh = 0;
            }

            if (Input.GetKeyDown(nextKey.Value))
            {
                play?.Add("player skipped: " + guidance.What);
                cursor.Forward(objectives, GameState.Read);
                nextRefresh = 0;
            }

            if (Input.GetKeyDown(doneKey.Value) && guidance.PendingEventId != null)
            {
                // The most useful line of all: something done that the guide did not see.
                play?.Add("player marked done: " + Describe(guidance.PendingEventId));
                markedDone.Add(guidance.PendingEventId);
                nextRefresh = 0;
            }

            if (Input.GetKeyDown(wayKey.Value))
            {
                if (guidance.OfferEventId != null)
                {
                    play?.Add("player took another way round: " + Describe(guidance.OfferEventId));
                    avoided.Add(guidance.OfferEventId);
                    nextRefresh = 0;
                }
                else if (guidance.Avoiding)
                {
                    play?.Add("player went back to the fight");
                    avoided.Clear();
                    nextRefresh = 0;
                }
            }
        }

        /// <summary>What is already done: read from the game, plus what the player told the guide.</summary>
        private void ReadWorld()
        {
            world.Look();
            done.Clear();
            done.UnionWith(saveEvents.Done(world.IsSet, GameState.Read));
            foreach (var id in done)
                if (readDone.Add(id)) play?.Add("read as done: " + Describe(id));
            if (done.Count != savedCount)
            {
                savedCount = done.Count;
                Logger.LogInfo("Already done in this save: " + savedCount + " map events");
            }
            done.UnionWith(markedDone);
        }

        /// <summary>
        /// Once for each save loaded, what it holds about fishing, for the play report. It is
        /// before the map gate because the fishing rooms are not on the map yet.
        /// </summary>
        private void LogFishing(string current)
        {
            if (fishingLogged || current.StartsWith("Menu") || current.StartsWith("Pre_Menu")) return;
            var data = PlayerData.instance;
            if (data == null) return;
            fishingLogged = true;
            try
            {
                play?.Add("save fishing: " + SaveDump.Fields(data, "Reel|Fish|Linecaster|Lure|Angler|Catch|Caught"));
                play?.Add("save fish entries: " + SaveDump.Entries(data, "Reelbug|Fish|Linecast|Lure|Trawl|Catch"));
                if (fish != null)
                {
                    var held = GameState.HeldItems();
                    var count = fish.Count(held.Contains, OwnsLure);
                    play?.Add("fish: " + count.Caught + " of " + count.Total + " you can try for, read as caught"
                        + " (lava lure " + GameState.FlagSet("hasLavaLure") + ", lifeblood lure "
                        + GameState.FlagSet("HasLocketLure") + ")");
                    // Each fish's name in the game's language, to tie them to the names a guide uses.
                    play?.Add("fish hints: " + string.Join("; ", fish.Fish.Select(f => f.Region).Distinct()
                        .Select(region => fish.Fish.First(f => f.Region == region))
                        .Select(f => f.Region + "=" + RegionLabel(f))));
                    play?.Add("fish names: " + string.Join("; ", fish.Fish.Select(f => f.Id + "=" + FishName(f))));
                }
                // Where a caught fish may be kept: the inventory of things collected, and where the submarine is.
                play?.Add("save collectables: " + SaveDump.Fields(data, "^(Collectables|BaySubmersibleLocation)$", 9000));
            }
            catch (System.Exception failure)
            {
                play?.Add("save fishing: cannot read (" + failure.GetType().Name + ")");
            }

            LogCollectibles(data);
        }

        /// <summary>
        /// What the save holds about the collectibles the guide cannot place yet (shop, race and quest
        /// pickups), for the play report: counters, and every flag that looks like one of them.
        /// </summary>
        private static readonly string[][] CollectibleTopics =
        {
            new[] { "masks", "Heart|Mask|Health|Shell|Frag" },
            new[] { "spools", "Spool|Silk|Segment" },
            new[] { "crests", "Crest|Hunter|Reaper|Wanderer|Beast|Witch|Architect|Shaman|Cursed|Cloakless" },
            new[] { "tools", "Tool|Pouch|Kit|Satchel|Needle|Nail" },
            new[] { "shops and quests", "Purchased|Merchant|Pilgrim|Bought|Sold|Quest|Race|Collected|Piece" }
        };

        private void LogCollectibles(object data)
        {
            // How the game names the places and people of the pickups the guide cannot place yet.
            try
            {
                play?.Add("game names (" + GameState.LanguageCode + "): "
                    + GameState.TextWhereKey("SONGCLAVE|JUBILANA|WANDERING|SPRINTMASTER|PEBB|GRINDLE|MASK_SHARD|HEART_PIECE"));
            }
            catch (System.Exception failure)
            {
                play?.Add("game names: cannot read (" + failure.GetType().Name + ")");
            }

            // Every quest the save knows, whole: wish board and other rewards hide collectibles.
            try { play?.Add("save quests: " + SaveDump.Fields(data, "^Quest", 70000)); }
            catch (System.Exception failure)
            {
                play?.Add("save quests: cannot read (" + failure.GetType().Name + ")");
            }

            foreach (var topic in CollectibleTopics)
            {
                try { play?.Add("save " + topic[0] + ": " + SaveDump.Fields(data, topic[1], 12000)); }
                catch (System.Exception failure)
                {
                    play?.Add("save " + topic[0] + ": cannot read (" + failure.GetType().Name + ")");
                }
            }
        }

        /// <summary>Drops what the player told the guide about the save in play.</summary>
        private void Forget()
        {
            fishingLogged = false;
            cursor.Reset();
            markedDone.Clear();
            avoided.Clear();
            dead = false;
            have = null;
            done.Clear();
            savedCount = -1;
            readDone.Clear();
            play?.Add("title screen");
        }

        private void Refresh(Vector2 hero)
        {
            var watch = timedRoute ? null : Stopwatch.StartNew();
            guidance = Navigator.Compute(graph, objectives, GameState.Read,
                cursor.Offset(objectives, GameState.Read),
                scene, hero.x, hero.y, node, done, Words, routes,
                fight => deaths.TooHard(Slot, fight), avoided,
                Collecting(), guidance);
            // Names as the player reads them in the game.
            guidance.What = Named(guidance.What);
            guidance.Where = Named(guidance.Where);
            if (watch != null)
            {
                timedRoute = true;
                Logger.LogInfo("First route took " + watch.ElapsedMilliseconds + " ms");
            }
            var hint = guidance.TargetX.HasValue
                ? new Vector2((float)guidance.TargetX.Value, (float)guidance.TargetY.Value)
                : (Vector2?)null;
            // Some rooms need a turn before the exit is in sight.
            var turn = guidance.UseDoor ? passages.Aim(scene, guidance.ExitScene, hero.x, hero.y) : null;
            if (turn.HasValue)
                target = new Vector2((float)turn.Value.X, (float)turn.Value.Y);
            else if (guidance.UseDoor)
                target = ExitLocator.TryFind(guidance.ExitScene, hint, out var exit) ? exit : (Vector2?)null;
            else
                target = hint;

            var report = scene + " [" + guidance.Node + "] " + guidance.What + " / " + guidance.Where
                + " -> " + (guidance.ExitScene ?? "this room");
            // Also while only moving, so a wrong needle can be traced to a spot.
            if (report == lastReport && Vector2.Distance(hero, reportedAt) < 15) return;
            lastReport = report;
            reportedAt = hero;
            var line = report + " | at " + Point(hero) + " aiming " + (target.HasValue ? Point(target.Value) : "-");
            Logger.LogDebug(line);
            play?.Add(line);
        }

        private static string Point(Vector2 point) =>
            "(" + Mathf.RoundToInt(point.x) + ", " + Mathf.RoundToInt(point.y) + ")";

        /// <summary>A pulsing dot on the collectible, while it is in the room in play.</summary>
        private void DrawMark()
        {
            if (!guidance.MarkX.HasValue || !guidance.MarkY.HasValue) return;
            if (!GameState.TryGetScreenPoint(new Vector2((float)guidance.MarkX.Value, (float)guidance.MarkY.Value),
                out var at)) return;
            var size = Screen.height * 0.018f;
            var pulse = 1 + 0.35f * Mathf.Sin(Time.unscaledTime * 4f);
            var previous = GUI.color;
            // A soft ring that breathes, and a steady dot in the middle.
            GUI.color = new Color(1f, 1f, 1f, 0.35f);
            GUI.DrawTexture(Ring(at, size * 2.2f * pulse), Dot.Texture);
            GUI.color = new Color(0.96f, 0.96f, 0.94f, 0.95f);
            GUI.DrawTexture(Ring(at, size), Dot.Texture);
            GUI.color = previous;
        }

        private static Rect Ring(Vector2 centre, float side) =>
            new Rect(centre.x - side / 2, centre.y - side / 2, side, side);

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (settings.ChoosingArrow)
            {
                sample.Draw();
                return;
            }
            if (settings.ChoosingStyle)
            {
                // A sample of the chosen panel, beside the menu.
                // The first objective serves as the example.
                var sample = objectives?.Steps[0];
                if (sample != null)
                    overlay.DrawSample(panelStyle.Value, Words.NextObjective, Named(sample.WhatIn(Words)),
                        Named(sample.WhereIn(Words)), "boss");
                return;
            }

            if (hidden || !enabledEntry.Value || !hudVisible || !GameState.TryGetHeroPosition(out _)) return;
            if (loadError != null)
            {
                overlay.Draw(panelStyle.Value, "Shakraguide", Words.LoadError, Words.CheckLog, null);
                return;
            }
            if (routeMode.Value == RouteMode.Fish && fish != null)
            {
                // No needle: the fish cannot be pointed at yet, only counted.
                overlay.Draw(panelStyle.Value, Words.FishTitle, fishTask, fishPlace, null);
                return;
            }

            if (guidance == null) return;
            needle.Draw();
            DrawMark();
            // The game keeps no record of these steps that the mod can read, so the player says.
            var place = guidance.PendingEventId == null ? guidance.Where
                : guidance.Where + " (" + doneKey.Value + ": " + Words.Done + ")";
            if (guidance.OfferEventId != null) place += " (" + wayKey.Value + ": " + Words.OtherWay + ")";
            else if (guidance.Avoiding) place += " (" + wayKey.Value + ": " + Words.BackToFight + ")";
            overlay.Draw(panelStyle.Value, Words.NextObjective, guidance.What, place, guidance.Emblem);
        }
    }
}
