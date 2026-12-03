using Guide.Core;
using UnityEngine;

namespace Guide.Plugin
{
    /// <summary>
    /// The arrow at the top centre, pointing the way: Hornet's needle, with silk hanging from its
    /// ring, or the mouse cursor. Measures are in needle units, the same ones tools/arrows.py draws with.
    /// </summary>
    internal sealed class Needle
    {
        private const float CanvasWidth = 192, CanvasHeight = 24, VisibleLength = 176;
        // A little longer than before: the needle is thin.
        private const float ScreenLength = 0.14f, CursorScreenSide = 0.07f;
        private const float Anchor = -87;
        private const float WindPerSpeed = 60, StrongestWind = 1500;

        private static readonly Color Silk = new Color32(0xd1, 0x36, 0x42, 0xff);
        private static readonly Color Edge = new Color32(0x0b, 0x0b, 0x0f, 0xff);

        private readonly SilkChain chain = new SilkChain(15, 5);
        private readonly Art art;
        private Texture2D thread, arrow;
        private float angle;
        private bool visible;
        private ArrowStyle style;
        private int level;

        private readonly float height, scale;

        /// <param name="art">Where the drawings come from.</param>
        /// <param name="height">How far down the screen it sits, as a share of the screen height.</param>
        /// <param name="scale">How many times its size in play it is drawn.</param>
        public Needle(Art art, float height = 0.09f, float scale = 1)
        {
            this.art = art;
            this.height = height;
            this.scale = scale;
        }

        private float Unit => Screen.height * ScreenLength * scale / VisibleLength;

        private Vector2 Centre => new Vector2(Screen.width * 0.5f, Screen.height * height);

        /// <summary>Call once per frame. A null direction hides the needle.</summary>
        public void Animate(Vector2? direction, Vector2 heroVelocity, float dt, ArrowStyle chosen, int needleLevel)
        {
            style = chosen;
            level = needleLevel;
            visible = direction.HasValue;
            if (!visible) return;
            // World y points up and screen y points down; the art points right.
            angle = -Mathf.Atan2(direction.Value.y, direction.Value.x) * Mathf.Rad2Deg;
            var radians = angle * Mathf.Deg2Rad;
            var anchor = Centre / Unit + new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * Anchor;
            // The silk trails behind Hornet's own movement.
            var wind = Vector2.ClampMagnitude(new Vector2(-heroVelocity.x, heroVelocity.y) * WindPerSpeed, StrongestWind);
            chain.Step(anchor.x, anchor.y, wind.x, wind.y, dt);
        }

        public void Draw()
        {
            if (!visible) return;
            var unit = Unit;
            var centre = Centre;
            var texture = art.Get(Arrow.Art(style, level));
            var turn = Arrow.Turn(style, angle);
            var size = style == ArrowStyle.Cursor
                ? Vector2.one * Screen.height * CursorScreenSide * scale
                : new Vector2(CanvasWidth, CanvasHeight) * unit;
            if (texture == null)
            {
                texture = arrow != null ? arrow : arrow = PlainArrow();
                size = Vector2.one * Screen.height * 0.055f;
                turn = angle;
            }

            var matrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(turn, centre);
            GUI.DrawTexture(new Rect(centre.x - size.x / 2, centre.y - size.y / 2, size.x, size.y), texture);
            GUI.matrix = matrix;

            // The silk belongs to the needle.
            if (style == ArrowStyle.Cursor) return;
            DrawThread(unit, 3.4f, Edge);
            DrawThread(unit, 1.9f, Silk);
        }

        private void DrawThread(float unit, float width, Color colour)
        {
            if (thread == null) thread = SoftStrip();
            var matrix = GUI.matrix;
            var previous = GUI.color;
            GUI.color = colour;
            var points = chain.Points;
            for (var i = 1; i < points.Count; i++)
            {
                var from = new Vector2((float)points[i - 1].X, (float)points[i - 1].Y) * unit;
                var to = new Vector2((float)points[i].X, (float)points[i].Y) * unit;
                var step = to - from;
                var thickness = width * unit * 1.3f;
                GUIUtility.RotateAroundPivot(Mathf.Atan2(step.y, step.x) * Mathf.Rad2Deg, from);
                GUI.DrawTexture(new Rect(from.x, from.y - thickness / 2, step.magnitude + thickness / 4, thickness), thread);
                GUI.matrix = matrix;
            }

            GUI.color = previous;
        }

        /// <summary>White strip with faded long edges, so rotated pieces look smooth.</summary>
        private static Texture2D SoftStrip()
        {
            var alpha = new[] { 0f, 0.55f, 1f, 1f, 1f, 1f, 0.55f, 0f };
            var texture = new Texture2D(1, alpha.Length, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (var y = 0; y < alpha.Length; y++) texture.SetPixel(0, y, new Color(1, 1, 1, alpha[y]));
            texture.Apply();
            return texture;
        }

        /// <summary>Stand-in when the needle art is missing.</summary>
        private static Texture2D PlainArrow()
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (var x = 0; x < size; x++)
            for (var y = 0; y < size; y++)
            {
                var offset = Mathf.Abs(y - (size - 1) / 2f);
                var shaft = x >= 6 && x < 34 && offset <= 8f;
                var head = x >= 34 && x < 60 && offset <= 60 - x;
                texture.SetPixel(x, y, shaft || head ? Color.white : Color.clear);
            }

            texture.Apply();
            return texture;
        }
    }
}
