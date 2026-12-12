using UnityEngine;

namespace Guide.Plugin
{
    /// <summary>A white disc with soft edges, drawn in code: no picture to ship.</summary>
    internal static class Dot
    {
        private static Texture2D texture;

        public static Texture2D Texture
        {
            get
            {
                if (texture != null) return texture;
                const int side = 64;
                texture = new Texture2D(side, side, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
                for (var y = 0; y < side; y++)
                for (var x = 0; x < side; x++)
                {
                    var distance = Vector2.Distance(new Vector2(x, y), new Vector2(side / 2f - 0.5f, side / 2f - 0.5f));
                    var alpha = Mathf.Clamp01((side / 2f - 1 - distance) / 3f);
                    texture.SetPixel(x, y, new Color(1, 1, 1, alpha));
                }

                texture.Apply();
                return texture;
            }
        }
    }
}
