using System;
using System.Linq;
using System.Reflection;
using BepInEx.Bootstrap;
using BepInEx.Logging;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Guide.Plugin
{
    /// <summary>
    /// Removes ModMenu's "Mods" button from Options when no other mod would use it:
    /// KEPA's settings are under Extras, so the screen behind it would be empty.
    /// </summary>
    internal sealed class ModsEntry
    {
        private static readonly string[] Ours =
        {
            "kepa.silksong.guide", "org.silksong-modding.modmenu", "org.silksong-modding.unityhelper"
        };

        private readonly ManualLogSource log;
        private object removed;
        private bool? wanted;

        public ModsEntry(ManualLogSource log) => this.log = log;

        public void Keep()
        {
            // Decided on the first frame, when every plugin has loaded.
            wanted ??= Chainloader.PluginInfos.Keys.Any(id => !Ours.Contains(id));
            if (wanted == true) return;
            try
            {
                const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static
                    | BindingFlags.NonPublic | BindingFlags.Public;
                var type = Type.GetType("Silksong.ModMenu.ModMenuPlugin, Silksong.ModMenu", true);
                var plugin = Object.FindFirstObjectByType(type);
                var button = type.GetField("modOptionsButton", Any)?.GetValue(plugin) as Object;
                // The game makes a new one whenever it rebuilds the menu.
                if (button == null || ReferenceEquals(button, removed)) return;
                removed = button;
                type.GetMethod("RemoveModsButton", Any).Invoke(plugin, null);
                log.LogInfo("Removed the empty Mods entry from Options");
            }
            catch (Exception error)
            {
                wanted = true;
                log.LogWarning("Cannot remove the Mods entry: " + error.Message);
            }
        }
    }
}
