using UnityEngine;
using UnityEngine.SceneManagement;

namespace Guide.Plugin
{
    internal static class GameState
    {
        private static HeroController hero;
        private static float nextSearch;

        public static string SceneName => SceneManager.GetActiveScene().name;

        /// <summary>False in menus, loads and any moment without Hornet.</summary>
        public static bool TryGetHeroPosition(out Vector2 position)
        {
            position = default;
            var scene = SceneName;
            if (scene.StartsWith("Menu") || scene.StartsWith("Pre_Menu")) return false;

            // Searched, not read from HeroController.instance, which logs errors when absent.
            if (hero == null && Time.unscaledTime >= nextSearch)
            {
                nextSearch = Time.unscaledTime + 1f;
                hero = Object.FindFirstObjectByType<HeroController>();
            }
            if (hero == null || !hero.gameObject.activeInHierarchy) return false;
            position = hero.transform.position;
            return true;
        }
    }
}
