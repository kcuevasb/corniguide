using Guide.Core;
using UnityEngine;

namespace Guide.Plugin
{
    internal enum PanelStyle
    {
        Deseo,
        Discreto,
        Estandarte
    }

    /// <summary>Objective panel at the top of the right third, in the player's style.</summary>
    internal sealed class Overlay
    {
        // How far the flourish art reaches from its middle line, as a share of its width.
        private const float FlourishReach = 0.0425f;

        private static readonly Color White = new Color32(0xf4, 0xf4, 0xf0, 0xff);
        private static readonly Color Soft = new Color32(0xd3, 0xd8, 0xd5, 0xff);
        private static readonly Color Red = new Color32(0xe0, 0x52, 0x5f, 0xff);
        private static readonly Color Rose = new Color32(0xf0, 0xa9, 0xaf, 0xff);

        private readonly Art art;
        private GUIStyle header, what, where;

        public Overlay(Art art) => this.art = art;

        /// <summary>The panel in play: top of the right third.</summary>
        public void Draw(PanelStyle style, string title, string task, string place, string emblem) =>
            At(style, Screen.width * 5f / 6f, Screen.height * 0.045f, title, task, place, emblem);

        /// <summary>A sample under the settings rows, above the menu's back button.</summary>
        public void DrawSample(PanelStyle style, string title, string task, string place, string emblem)
        {
            var banner = style == PanelStyle.Estandarte;
            // The banner is the tallest, so it starts a little higher.
            var pivot = new Vector2(Screen.width / 2f, Screen.height * (banner ? 0.62f : 0.63f));
            var matrix = GUI.matrix;
            // It is also shrunk to fit the gap.
            if (banner)
                GUIUtility.ScaleAroundPivot(
                    Vector2.one * Mathf.Min(1, Screen.height * 0.21f / (BannerWidth * 340f / 212f)), pivot);
            At(style, pivot.x, pivot.y, title, task, place, emblem);
            GUI.matrix = matrix;
        }

        private static float BannerWidth => Mathf.Min(Screen.width * 0.17f, Screen.height * 0.28f);

        private void At(PanelStyle style, float centreX, float top, string title, string task, string place,
            string emblem)
        {
            Prepare();
            var icon = emblem == null ? null : art.Get("emblem_" + emblem);
            switch (style)
            {
                case PanelStyle.Estandarte:
                    Banner(centreX, top, title, task, place, icon);
                    break;
                case PanelStyle.Discreto:
                    Plain(centreX, top, task, place, icon);
                    break;
                default:
                    Wish(centreX, top, title, task, place, icon);
                    break;
            }
        }

        private static float PanelWidth => Mathf.Min(Screen.width * 0.22f, Screen.height * 0.4f);

        private void Wish(float centreX, float top, string title, string task, string place, Texture2D icon)
        {
            var width = PanelWidth;
            var gap = Screen.height * 0.006f;
            var inner = width - gap * 4;
            var heading = title.ToUpperInvariant();
            // The flourishes straddle the edges, so the text starts below their inner half.
            var stack = PanelLayout.Stack(width * FlourishReach + gap, gap,
                icon == null ? 0 : Screen.height * 0.04f,
                Height(header, heading, inner), Height(what, task, inner), Height(where, place, inner));
            var height = (float)stack.Height;

            var previous = GUI.color;
            GUI.color = new Color(0.02f, 0.02f, 0.02f, 0.72f);
            GUI.DrawTexture(new Rect(centreX - width / 2, top, width, height), Texture2D.whiteTexture);
            GUI.color = previous;
            Flourish(centreX, top, width, false);
            Flourish(centreX, top + height, width, true);

            Icon(centreX, top + (float)stack.Tops[0], Screen.height * 0.04f, icon);
            Line(header, heading, centreX, top + (float)stack.Tops[1], inner, Red);
            Line(what, task, centreX, top + (float)stack.Tops[2], inner, White);
            Line(where, place, centreX, top + (float)stack.Tops[3], inner, Soft);
        }

        private void Plain(float centreX, float top, string task, string place, Texture2D icon)
        {
            var width = PanelWidth;
            var ornament = width * 0.7f;
            var stack = PanelLayout.Stack(0, Screen.height * 0.006f,
                icon == null ? 0 : Screen.height * 0.035f,
                Height(what, task, width), ornament * FlourishReach * 2, Height(where, place, width));

            Icon(centreX, top + (float)stack.Tops[0], Screen.height * 0.035f, icon);
            Line(what, task, centreX, top + (float)stack.Tops[1], width, White);
            Flourish(centreX, top + (float)stack.Tops[2] + ornament * FlourishReach, ornament, true);
            Line(where, place, centreX, top + (float)stack.Tops[3], width, Soft);
        }

        private void Banner(float centreX, float top, string title, string task, string place, Texture2D icon)
        {
            // Positions in the banner art's own units (212 x 340).
            var width = BannerWidth;
            var unit = width / 212f;
            var left = centreX - width / 2;
            var cloth = art.Get("banner");
            if (cloth != null) GUI.DrawTexture(new Rect(left, top, width, 340 * unit), cloth);

            var inner = 126 * unit;
            if (icon != null)
                GUI.DrawTexture(new Rect(centreX - 18 * unit, top + 62 * unit, 36 * unit, 36 * unit), icon);
            var y = Line(header, title.ToUpperInvariant(), centreX, top + 112 * unit, inner, Rose);
            Flourish(centreX, y + 8 * unit, inner * 0.8f, false);
            y = Line(what, task, centreX, y + 18 * unit, inner, White);
            y = Line(where, place, centreX, y + 6 * unit, inner, Soft);
            Flourish(centreX, Mathf.Max(top + 250 * unit, y + 10 * unit), inner * 0.8f, true);
        }

        private static void Icon(float centreX, float y, float side, Texture2D icon)
        {
            if (icon != null) GUI.DrawTexture(new Rect(centreX - side / 2, y, side, side), icon);
        }

        /// <summary>White ornament centred on a height; flipped for the lower edge.</summary>
        private void Flourish(float centreX, float centreY, float width, bool flipped)
        {
            var texture = art.Get("flourish");
            if (texture == null) return;
            var height = width * 96f / 800f;
            var area = new Rect(centreX - width / 2, centreY - height / 2, width, height);
            GUI.DrawTextureWithTexCoords(area, texture, flipped ? new Rect(0, 1, 1, -1) : new Rect(0, 0, 1, 1));
        }

        private static float Height(GUIStyle style, string text, float width) =>
            style.CalcHeight(new GUIContent(text), width);

        /// <summary>Wrapped, centred text with a shadow; returns where the next line starts.</summary>
        private static float Line(GUIStyle style, string text, float centreX, float y, float width, Color colour)
        {
            var area = new Rect(centreX - width / 2, y, width, Height(style, text, width));
            style.normal.textColor = new Color(0, 0, 0, 0.85f);
            GUI.Label(new Rect(area.x + 1, area.y + 1, area.width, area.height), text, style);
            style.normal.textColor = colour;
            GUI.Label(area, text, style);
            return area.yMax;
        }

        private void Prepare()
        {
            if (header == null)
            {
                var serif = Font.CreateDynamicFontFromOSFont(
                    // The last two supply Chinese characters.
                    new[] { "Palatino Linotype", "Georgia", "Microsoft YaHei", "SimSun" }, 20);
                header = Text(serif, FontStyle.Normal);
                what = Text(serif, FontStyle.Normal);
                where = Text(serif, FontStyle.Italic);
            }

            header.fontSize = Mathf.Max(10, Screen.height / 78);
            what.fontSize = Mathf.Max(13, Screen.height / 48);
            where.fontSize = Mathf.Max(11, Screen.height / 62);
        }

        private static GUIStyle Text(Font font, FontStyle style) => new GUIStyle(GUI.skin.label)
        {
            font = font,
            fontStyle = style,
            alignment = TextAnchor.UpperCenter,
            wordWrap = true
        };
    }
}
