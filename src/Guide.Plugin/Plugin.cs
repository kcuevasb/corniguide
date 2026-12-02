using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using Guide.Core;
using UnityEngine;

namespace Guide.Plugin
{
    [BepInPlugin("kepa.silksong.guide", "Silksong Guide", "0.4.2")]
    public class Plugin : BaseUnityPlugin
    {
        private readonly Overlay overlay = new Overlay();
        private readonly HashSet<string> markedDone = new HashSet<string>();
        private ConfigEntry<KeyCode> hideKey, previousKey, nextKey, doneKey;
        private Graph graph;
        private ObjectiveList objectives;
        private Guidance guidance;
        private Vector2? target;
        private string scene, node, loadError, lastReport;
        private bool hidden;
        private int offset;
        private float nextRefresh;

        private void Awake()
        {
            hideKey = Config.Bind("Keys", "Hide", KeyCode.F6, "Show or hide the guide");
            previousKey = Config.Bind("Keys", "PreviousStep", KeyCode.F7, "Go back one objective");
            nextKey = Config.Bind("Keys", "NextStep", KeyCode.F8, "Skip one objective");
            doneKey = Config.Bind("Keys", "MarkDone", KeyCode.F9, "I already did the pending boss or lever");
            try
            {
                var folder = Path.GetDirectoryName(Info.Location);
                graph = Graph.Load(File.ReadAllText(Path.Combine(folder, "graph.json")));
                objectives = ObjectiveList.Load(File.ReadAllText(Path.Combine(folder, "objectives.json")));
                Logger.LogInfo("Silksong Guide loaded: " + objectives.Steps.Count + " objectives");
            }
            catch (Exception error)
            {
                loadError = error.Message;
                Logger.LogError("Cannot load the guide data: " + error);
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(hideKey.Value)) hidden = !hidden;
            if (Input.GetKeyDown(previousKey.Value)) Move(-1);
            if (Input.GetKeyDown(nextKey.Value)) Move(1);
            if (Input.GetKeyDown(doneKey.Value) && guidance?.PendingEventId != null)
            {
                markedDone.Add(guidance.PendingEventId);
                nextRefresh = 0;
            }

            if (loadError != null) return;
            var current = GameState.SceneName;
            if (current != scene)
            {
                node = Navigator.Arrival(graph, node, current);
                scene = current;
                guidance = null;
                nextRefresh = 0;
            }
            if (!GameState.TryGetHeroPosition(out var hero)) return;

            var area = graph.NodeAt(current, hero.x, hero.y, node);
            if (area != node)
            {
                node = area;
                nextRefresh = 0;
            }

            // Exits move into place a moment after the scene does, so keep looking.
            if (Time.unscaledTime >= nextRefresh)
            {
                nextRefresh = Time.unscaledTime + 0.5f;
                Refresh(hero);
            }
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
            if (hidden || !GameState.TryGetHeroPosition(out var hero)) return;
            if (loadError != null)
            {
                overlay.Draw(null, "Guía", "Error al cargar", "Mira el registro de BepInEx");
                return;
            }
            if (guidance == null) return;
            var direction = target.HasValue ? target.Value - hero : (Vector2?)null;
            overlay.Draw(direction, "Siguiente objetivo", guidance.What, guidance.Where);
        }
    }
}
