using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using Guide.Core;
using Silksong.ModMenu.Plugin;
using Silksong.ModMenu.Screens;
using UnityEngine;

namespace Guide.Plugin
{
    [BepInPlugin("kepa.silksong.guide", "KEPA", "0.7.6")]
    [BepInDependency("org.silksong-modding.modmenu")]
    public class Plugin : BaseUnityPlugin, IModMenuCustomMenu
    {
        private readonly SettingsMenu settings = new SettingsMenu();
        private Overlay overlay;
        private Needle needle;
        private TitleMark titleMark;
        private readonly HashSet<string> markedDone = new HashSet<string>();
        private ConfigEntry<KeyCode> hideKey, previousKey, nextKey, doneKey, styleKey;
        private ConfigEntry<bool> enabledEntry;
        private ConfigEntry<PanelStyle> panelStyle;
        private Vector2? lastHero;
        private Vector2 heroVelocity;
        private Graph graph;
        private ObjectiveList objectives;
        private Guidance guidance;
        private Vector2? target;
        private string scene, node, loadError, lastReport;
        private string area, previousArea;
        private bool hidden, hudVisible = true;
        private int offset;
        private float nextRefresh;

        // ModMenu lists these under Options > Mods.
        public string ModMenuName() => "KEPA";

        public AbstractMenuScreen BuildCustomMenu() => settings.Build(enabledEntry, panelStyle);

        private void Awake()
        {
            hideKey = Config.Bind("Keys", "Hide", KeyCode.F6, "Show or hide the guide");
            previousKey = Config.Bind("Keys", "PreviousStep", KeyCode.F7, "Go back one objective");
            nextKey = Config.Bind("Keys", "NextStep", KeyCode.F8, "Skip one objective");
            doneKey = Config.Bind("Keys", "MarkDone", KeyCode.F9, "I already did the pending boss or lever");
            styleKey = Config.Bind("Keys", "NextStyle", KeyCode.F10, "Change the panel style");
            enabledEntry = Config.Bind("General", "Enabled", true, "Show the guide");
            panelStyle = Config.Bind("Look", "PanelStyle", PanelStyle.Deseo, "Look of the objective panel");
            var art = new Art(Path.Combine(Path.GetDirectoryName(Info.Location), "art"), Logger);
            overlay = new Overlay(art);
            needle = new Needle(art);
            titleMark = new TitleMark(art, Info.Metadata.Version.ToString(), Logger);
            try
            {
                var folder = Path.GetDirectoryName(Info.Location);
                graph = Graph.Load(File.ReadAllText(Path.Combine(folder, "graph.json")));
                objectives = ObjectiveList.Load(File.ReadAllText(Path.Combine(folder, "objectives.json")));
                Logger.LogInfo("KEPA loaded: " + objectives.Steps.Count + " objectives");
            }
            catch (Exception error)
            {
                loadError = error.Message;
                Logger.LogError("Cannot load the guide data: " + error);
            }
        }

        private void Update()
        {
            titleMark.Keep();

            if (Input.GetKeyDown(hideKey.Value)) hidden = !hidden;
            if (Input.GetKeyDown(previousKey.Value)) Move(-1);
            if (Input.GetKeyDown(nextKey.Value)) Move(1);
            if (Input.GetKeyDown(doneKey.Value) && guidance?.PendingEventId != null)
            {
                markedDone.Add(guidance.PendingEventId);
                nextRefresh = 0;
            }

            if (Input.GetKeyDown(styleKey.Value))
                panelStyle.Value = (PanelStyle)(((int)panelStyle.Value + 1) % 3);

            if (GameState.HudVisible != hudVisible)
            {
                hudVisible = !hudVisible;
                Logger.LogInfo("Health display " + (hudVisible ? "shown" : "hidden"));
            }

            if (loadError != null) return;
            var current = GameState.SceneName;
            if (current != scene)
            {
                node = Navigator.Arrival(graph, node, current);
                scene = current;
                guidance = null;
                lastHero = null;
                nextRefresh = 0;
            }
            if (!GameState.TryGetHeroPosition(out var hero)) return;

            var here = graph.NodeAt(current, hero.x, hero.y, node);
            if (here != node)
            {
                node = here;
                nextRefresh = 0;
            }
            Track(here);

            // Exits move into place a moment after the scene does, so keep looking.
            if (Time.unscaledTime >= nextRefresh)
            {
                nextRefresh = Time.unscaledTime + 0.5f;
                Refresh(hero);
            }

            Animate(hero);
        }

        /// <summary>Crossing a passage that was closed tells that what closed it is done.</summary>
        private void Track(string here)
        {
            if (here == null || here == area) return;
            foreach (var done in Navigator.Passed(graph, previousArea, area, here))
                if (markedDone.Add(done)) Logger.LogInfo("Passed " + area + " -> " + here + ", done: " + done);
            previousArea = area;
            area = here;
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
            needle.Animate(direction, heroVelocity, dt);
        }

        private void Move(int delta)
        {
            offset += delta;
            nextRefresh = 0;
        }

        private void Refresh(Vector2 hero)
        {
            guidance = Navigator.Compute(graph, objectives, GameState.Read, offset,
                scene, hero.x, hero.y, node, markedDone);
            var hint = guidance.TargetX.HasValue
                ? new Vector2((float)guidance.TargetX.Value, (float)guidance.TargetY.Value)
                : (Vector2?)null;
            if (guidance.UseDoor)
                target = ExitLocator.TryFind(guidance.ExitScene, hint, out var exit) ? exit : (Vector2?)null;
            else
                target = hint;

            var report = scene + " [" + guidance.Node + "] " + guidance.What + " / " + guidance.Where
                + " -> " + (guidance.ExitScene ?? "this room");
            if (report == lastReport) return;
            lastReport = report;
            Logger.LogInfo(report + " | at " + Point(hero) + " aiming " + (target.HasValue ? Point(target.Value) : "-"));
        }

        private static string Point(Vector2 point) =>
            "(" + Mathf.RoundToInt(point.x) + ", " + Mathf.RoundToInt(point.y) + ")";

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (settings.ChoosingStyle)
            {
                // A sample of the chosen panel, beside the menu.
                overlay.DrawSample(panelStyle.Value, "Siguiente objetivo", "Derrota a Moss Mother",
                    "Capilla en ruinas", "boss");
                return;
            }

            if (hidden || !enabledEntry.Value || !hudVisible || !GameState.TryGetHeroPosition(out _)) return;
            if (loadError != null)
            {
                overlay.Draw(panelStyle.Value, "KEPA", "Error al cargar", "Mira el registro de BepInEx", null);
                return;
            }
            if (guidance == null) return;
            needle.Draw();
            overlay.Draw(panelStyle.Value, "Siguiente objetivo", guidance.What, guidance.Where, guidance.Emblem);
        }
    }
}
