using System.Linq;
using System.Text.RegularExpressions;
using BepInEx.Logging;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Guide.Plugin
{
    /// <summary>The mod's mark and version on the title screen, lined up with Team Cherry's.</summary>
    internal sealed class TitleMark
    {
        // Heights and positions are shares of the screen height, measured on Team Cherry's mark.
        private const float CentreX = 0.32f, LogoY = 0.828f, LogoHeight = 0.058f, NameY = 0.871f, VersionY = 0.8956f;
        // Team Cherry's letters are a tenth taller than Calibri's at the same width.
        private const float NameStretch = 1.1f;
        // Text is rasterised this many times larger and shrunk, for smooth edges.
        private const int Sharpness = 2;

        private readonly Art art;
        private readonly string version;
        private readonly ManualLogSource log;
        private GUIStyle name, number;
        private Font gameFont;
        private float nextSearch, nextMenuSearch;
        private UIManager menu;

        public TitleMark(Art art, string version, ManualLogSource log)
        {
            this.art = art;
            this.version = version;
            this.log = log;
        }

        public void Draw()
        {
            if (menu == null && Time.unscaledTime >= nextMenuSearch)
            {
                nextMenuSearch = Time.unscaledTime + 1;
                menu = Object.FindFirstObjectByType<UIManager>();
            }

            if (menu == null || menu.mainMenuScreen == null || !menu.mainMenuScreen.gameObject.activeInHierarchy) return;
            var group = menu.mainMenuScreen.GetComponent<CanvasGroup>();
            var alpha = group == null ? 1 : group.alpha;
            if (alpha <= 0.01f) return;
            FindGameFont();
            Prepare();

            float screen = Screen.height;
            var centreX = screen * CentreX;
            var previous = GUI.color;
            // Follow the menu's fades.
            GUI.color = new Color(1, 1, 1, alpha);

            var logo = art.Get("logo");
            if (logo != null)
            {
                var height = screen * LogoHeight;
                var width = height * logo.width / logo.height;
                GUI.DrawTexture(new Rect(centreX - width / 2, screen * LogoY - height / 2, width, height), logo);
            }

            Centred(name, "kepa", centreX, screen * NameY, NameStretch);
            Centred(number, version, centreX, screen * VersionY, 1);
            GUI.color = previous;
        }

        private static void Centred(GUIStyle style, string text, float x, float y, float stretch)
        {
            var matrix = GUI.matrix;
            var pivot = new Vector2(x, y);
            GUIUtility.ScaleAroundPivot(new Vector2(1, stretch) / Sharpness, pivot);
            var size = new Vector2(Screen.height * 0.2f, Screen.height * 0.05f) * Sharpness;
            GUI.Label(new Rect(pivot - size / 2, size), text, style);
            GUI.matrix = matrix;
        }

        /// <summary>Borrows the font of the game's own version number; nothing is copied or shipped.</summary>
        private void FindGameFont()
        {
            if (gameFont != null || Time.unscaledTime < nextSearch) return;
            nextSearch = Time.unscaledTime + 2;
            var label = Object.FindObjectsByType<Text>(FindObjectsSortMode.None)
                .FirstOrDefault(t => Regex.IsMatch(t.text.Trim(), @"^\d+\.\d+\.\d+"));
            if (label == null) return;
            gameFont = label.font;
            number = null;
            log.LogInfo("Title mark uses the version label's font: " + gameFont.name);
        }

        private void Prepare()
        {
            if (number == null)
            {
                // Calibri Bold matches Team Cherry's name glyph for glyph; it is the player's own copy.
                name = Text(Font.CreateDynamicFontFromOSFont(new[] { "Calibri", "Carlito", "Segoe UI", "Arial" }, 20),
                    FontStyle.Bold);
                number = Text(gameFont != null
                    ? gameFont
                    : Font.CreateDynamicFontFromOSFont(new[] { "Palatino Linotype", "Georgia" }, 20), FontStyle.Normal);
            }

            name.fontSize = Sharpness * Mathf.Max(12, Mathf.RoundToInt(Screen.height / 47.7f));
            number.fontSize = Sharpness * Mathf.Max(10, Mathf.RoundToInt(Screen.height / 54f));
        }

        private static GUIStyle Text(Font font, FontStyle style)
        {
            var text = new GUIStyle(GUI.skin.label) { font = font, fontStyle = style, alignment = TextAnchor.MiddleCenter };
            text.normal.textColor = Color.white;
            return text;
        }
    }
}
