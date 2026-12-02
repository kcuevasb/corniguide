using System.Linq;
using BepInEx;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Guide.Plugin
{
    [BepInPlugin("kepa.silksong.guide", "Silksong Guide", "0.2.0")]
    public class Plugin : BaseUnityPlugin
    {
        private readonly Overlay overlay = new Overlay();
        private TransitionPoint target;
        private string loggedScene;
        private float nextRefresh;

        private void Awake() => Logger.LogInfo("Silksong Guide loaded");

        // Exits appear a moment after the scene does, so look them up periodically.
        private void Update()
        {
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + 1f;
            if (!GameState.TryGetHeroPosition(out _)) return;

            var exits = ExitLocator.All();
            target = exits.FirstOrDefault();
            var scene = SceneManager.GetActiveScene().name;
            if (scene == loggedScene || exits.Count == 0) return;
            loggedScene = scene;
            Logger.LogInfo("Scene " + scene + ": " + string.Join("; ", exits.Select(
                point => point.name + " -> " + point.targetScene + " @ " + (Vector2)point.transform.position)));
        }

        private void OnGUI()
        {
            if (!GameState.TryGetHeroPosition(out var hero)) return;
            var found = target != null;
            var direction = found ? (Vector2)target.transform.position - hero : (Vector2?)null;
            overlay.Draw(direction, "Prueba de la flecha",
                found ? "Ir a: " + target.targetScene : "Sin salidas",
                "Sala: " + GameState.SceneName);
        }
    }
}
