using System.Collections.Generic;
using UnityEngine;

namespace Guide.Plugin
{
    /// <summary>
    /// Read-only look at the levers, walls and fights the game remembers: the save for rooms
    /// already left, and the objects themselves for the room in play, which are saved later.
    /// </summary>
    internal sealed class WorldState
    {
        private readonly Dictionary<string, PersistentBoolItem> here = new Dictionary<string, PersistentBoolItem>();
        private float nextSearch;

        /// <summary>Call when the room changes.</summary>
        public void Forget()
        {
            here.Clear();
            nextSearch = 0;
        }

        /// <summary>Looks for the room's objects now and then: some appear after the room does.</summary>
        public void Look()
        {
            if (Time.unscaledTime < nextSearch) return;
            nextSearch = Time.unscaledTime + 5;
            foreach (var item in Object.FindObjectsByType<PersistentBoolItem>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var data = item.ItemData;
                if (data != null) here[Key(data.SceneName, data.ID)] = item;
            }
        }

        public bool IsSet(string scene, string id)
        {
            if (here.TryGetValue(Key(scene, id), out var item) && item != null && IsSetNow(item)) return true;
            var saved = SceneData.instance;
            return saved != null && saved.PersistentBools.TryGetValue(scene, id, out var data) && data.Value;
        }

        /// <summary>
        /// Asks the object itself, as the game does before saving it; nothing reaches the
        /// save. An object not ready to answer counts as not set.
        /// </summary>
        private static bool IsSetNow(PersistentBoolItem item)
        {
            try { return item.GetCurrentValue(); }
            catch (System.Exception) { return false; }
        }

        private static string Key(string scene, string id) => scene + "\n" + id;
    }
}
