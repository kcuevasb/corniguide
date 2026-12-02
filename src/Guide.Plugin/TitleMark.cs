using UnityEngine;

namespace Guide.Plugin
{
    /// <summary>KEPA and its version on the title screen, beside Team Cherry's own mark.</summary>
    internal sealed class TitleMark
    {
        private readonly Art art;
        private readonly string version;
        private GUIStyle name, number;

        public TitleMark(Art art, string version)
        {
            this.art = art;
            this.version = version;
        }

        public void Draw(UIManager menu)
        {
            if (menu == null || menu.mainMenuScreen == null || !menu.mainMenuScreen.gameObject.activeInHierarchy) return;
            var group = menu.mainMenuScreen.GetComponent<CanvasGroup>();
            var alpha = group == null ? 1 : group.alpha;
            if (alpha <= 0.01f) return;
            Prepare();

            // Heights are shares of the screen, matching where Team Cherry's mark sits.
            float screen = Screen.height;
            var centreX = screen * 0.34f;
            var previous = GUI.color;
            // Follow the menu's fades.
            GUI.color = new Color(1, 1, 1, alpha);

            var needle = art.Get("needle");
            if (needle != null)
            {
                // The art points right; stand it up. Its drawn part is 167 of its 192 units.
                var length = screen * 0.07f * 192f / 167f;
                var centre = new Vector2(centreX, screen * 0.84f);
                var matrix = GUI.matrix;
                GUIUtility.RotateAroundPivot(-90, centre);
                GUI.DrawTexture(new Rect(centre.x - length / 2, centre.y - length / 12, length, length / 6), needle);
                GUI.matrix = matrix;
            }

            var width = screen * 0.2f;
            GUI.Label(new Rect(centreX - width / 2, screen * 0.866f, width, screen * 0.035f), "KEPA", name);
            GUI.Label(new Rect(centreX - width / 2, screen * 0.894f, width, screen * 0.03f), version, number);
            GUI.color = previous;
        }

        private void Prepare()
        {
            if (name == null)
            {
                var serif = Font.CreateDynamicFontFromOSFont(new[] { "Palatino Linotype", "Georgia" }, 20);
                name = Text(serif, FontStyle.Bold);
                number = Text(serif, FontStyle.Normal);
            }

            name.fontSize = Mathf.Max(12, Screen.height / 46);
            number.fontSize = Mathf.Max(10, Screen.height / 60);
        }

        private static GUIStyle Text(Font font, FontStyle style)
        {
            var text = new GUIStyle(GUI.skin.label) { font = font, fontStyle = style, alignment = TextAnchor.UpperCenter };
            text.normal.textColor = Color.white;
            return text;
        }
    }
}
