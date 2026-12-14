using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Guide.Plugin
{
    internal static class GameState
    {
        private static HeroController hero;
        private static float nextSearch;

        public static string SceneName => SceneManager.GetActiveScene().name;

        /// <summary>The language the game is set to, such as EN, ES or ZH.</summary>
        public static string LanguageCode => TeamCherry.Localization.Language.CurrentLanguage().ToString();

        /// <summary>The game's own text, in the language it is set to; null when it has none.</summary>
        public static string GameText(string sheet, string key) =>
            TeamCherry.Localization.Language.Has(key, sheet)
                ? TeamCherry.Localization.Language.Get(key, sheet)
                : null;

        /// <summary>
        /// The game's own text, in the language it is set to, of every entry whose key matches:
        /// written as "sheet|key=text", to learn how the game names something.
        /// </summary>
        public static string TextWhereKey(string pattern, int most = 80)
        {
            var match = new System.Text.RegularExpressions.Regex(pattern, System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            var found = new System.Collections.Generic.List<string>();
            foreach (var sheet in TeamCherry.Localization.Language.GetSheets())
                foreach (var key in TeamCherry.Localization.Language.GetKeys(sheet))
                {
                    if (!match.IsMatch(key) || found.Count >= most) continue;
                    found.Add(sheet + "|" + key + "=" + GameText(sheet, key));
                }

            return string.Join("; ", found);
        }

        /// <summary>Read-only look at a PlayerData member; null when there is no such member.</summary>
        public static object Read(string field)
        {
            var data = PlayerData.instance;
            if (data == null) return null;
            if (!Fields.TryGetValue(field, out var info))
                Fields[field] = info = typeof(PlayerData).GetField(field);
            return info?.GetValue(data);
        }

        /// <summary>True when the save has this tool, however Hornet got it; read only.</summary>
        public static bool ToolOwned(string name) => PlayerData.instance?.GetToolData(name).IsUnlocked == true;

        /// <summary>
        /// The items the save has: those in the inventory of collected things, and those already
        /// handed in to a collection board (a handed-in fish leaves the inventory). Empty before a
        /// save is loaded. Read only.
        /// </summary>
        public static HashSet<string> HeldItems()
        {
            var held = new HashSet<string>();
            var data = PlayerData.instance;
            if (data == null) return held;
            foreach (var entry in Table(data.Collectables))
                held.Add(entry.Key);
            foreach (var entry in Table(data.ReelbugsDeposited))
                if (entry.Value?.GetType().GetField("IsDeposited", AnyMember)?.GetValue(entry.Value) is true)
                    held.Add(entry.Key);
            return held;
        }

        /// <summary>The name and value of each entry of one of the game's saved tables.</summary>
        private static IEnumerable<KeyValuePair<string, object>> Table(object owner)
        {
            var table = owner?.GetType().GetField("RuntimeData", AnyMember)?.GetValue(owner)
                as System.Collections.IDictionary;
            if (table == null) yield break;
            foreach (System.Collections.DictionaryEntry entry in table)
                if (entry.Key is string name) yield return new KeyValuePair<string, object>(name, entry.Value);
        }

        /// <summary>True when the save has this quest finished; read only.</summary>
        public static bool QuestDone(string name)
        {
            var data = PlayerData.instance;
            if (data == null) return false;
            foreach (var entry in Table(data.QuestCompletionData))
                if (entry.Key == name)
                    return entry.Value?.GetType().GetField("IsCompleted", AnyMember)?.GetValue(entry.Value) is true;
            return false;
        }

        private const BindingFlags AnyMember = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        /// <summary>True when the save's yes/no flag of this name is set; read only.</summary>
        public static bool FlagSet(string name) => Read(name) is true;

        private static readonly Dictionary<string, FieldInfo> Fields = new Dictionary<string, FieldInfo>();

        /// <summary>False while the game puts away its health display: dialogues, cutscenes.</summary>
        public static bool HudVisible
        {
            get
            {
                var cameras = GameCameras.SilentInstance;
                return cameras == null || cameras.IsHudVisible;
            }
        }

        /// <summary>Where a point of the room is on the screen, in GUI pixels; false when out of sight.</summary>
        public static bool TryGetScreenPoint(Vector2 world, out Vector2 screen)
        {
            screen = default;
            var camera = GameCameras.SilentInstance?.mainCamera;
            if (camera == null) return false;
            var point = camera.WorldToScreenPoint(new Vector3(world.x, world.y, 0f));
            if (point.z < 0) return false;
            screen = new Vector2(point.x, Screen.height - point.y);
            return true;
        }

        /// <summary>True from the moment Hornet is killed until the game brings her back.</summary>
        public static bool HeroDead => hero != null && hero.cState.dead;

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
