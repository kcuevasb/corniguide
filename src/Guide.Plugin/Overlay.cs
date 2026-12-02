using UnityEngine;

namespace Guide.Plugin
{
    /// <summary>Arrow at the top centre, legend at the top of the right third.</summary>
    internal sealed class Overlay
    {
        private const int Size = 64;
        private Texture2D arrow;
        private GUIStyle header;
        private GUIStyle line;

        /// <param name="direction">World direction from Hornet to the target; null hides the arrow.</param>
        public void Draw(Vector2? direction, string title, string what, string where)
        {
            Prepare();
            var centreY = Screen.height * 0.09f;

            if (direction.HasValue)
            {
                var side = Screen.height * 0.055f;
                var centre = new Vector2(Screen.width * 0.5f, centreY);
                // World y points up and GUI y points down; the texture points right.
                var angle = -Mathf.Atan2(direction.Value.y, direction.Value.x) * Mathf.Rad2Deg;
                var matrix = GUI.matrix;
                GUIUtility.RotateAroundPivot(angle, centre);
                GUI.DrawTexture(new Rect(centre.x - side / 2, centre.y - side / 2, side, side), arrow);
                GUI.matrix = matrix;
            }

            var height = header.fontSize * 1.4f;
            var box = new Rect(Screen.width * 5f / 6f - Screen.width * 0.11f, centreY - height * 1.5f,
                Screen.width * 0.22f, height * 3.3f);
            GUI.Box(box, GUIContent.none);
            GUI.Label(new Rect(box.x, box.y + height * 0.1f, box.width, height), title, header);
            GUI.Label(new Rect(box.x, box.y + height * 1.1f, box.width, height), what, line);
            GUI.Label(new Rect(box.x, box.y + height * 2.1f, box.width, height), where, line);
        }

        private void Prepare()
        {
            var fontSize = Mathf.Max(12, Screen.height / 55);
            if (header == null)
            {
                header = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
                header.normal.textColor = new Color(0.75f, 0.75f, 0.8f);
                line = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
                line.normal.textColor = Color.white;
                arrow = BuildArrow();
            }
            header.fontSize = fontSize;
            line.fontSize = fontSize;
        }

        private static Texture2D BuildArrow()
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (var x = 0; x < Size; x++)
            for (var y = 0; y < Size; y++)
            {
                var offset = Mathf.Abs(y - (Size - 1) / 2f);
                var shaft = x >= 6 && x < 34 && offset <= 8f;
                var head = x >= 34 && x < 60 && offset <= 60 - x;
                texture.SetPixel(x, y, shaft || head ? Color.white : Color.clear);
            }
            texture.Apply();
            return texture;
        }
    }
}
