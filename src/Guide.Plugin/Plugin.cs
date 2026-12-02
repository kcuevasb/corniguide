using BepInEx;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Guide.Plugin
{
    [BepInPlugin("kepa.silksong.guide", "Silksong Guide", "0.1.0")]
    public class Plugin : BaseUnityPlugin
    {
        private GUIStyle style;

        private void Awake()
        {
            Logger.LogInfo("Silksong Guide loaded");
            SceneManager.activeSceneChanged += (_, next) => Logger.LogInfo("Scene: " + next.name);
        }

        private void OnGUI()
        {
            if (style == null)
                style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter };
            style.fontSize = Mathf.Max(14, Screen.height / 40);
            var area = new Rect(0, Screen.height * 0.04f, Screen.width, style.fontSize * 2);
            GUI.Label(area, "Sala: " + SceneManager.GetActiveScene().name, style);
        }
    }
}
