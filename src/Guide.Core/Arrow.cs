using System;

namespace Guide.Core
{
    /// <summary>What points the way: Hornet's needle, or the game's mouse cursor.</summary>
    public enum ArrowStyle
    {
        Weapon,
        Cursor
    }

    /// <summary>Which drawing the arrow uses and how far it is turned.</summary>
    public static class Arrow
    {
        /// <summary>The needle can be improved four times.</summary>
        private const int TopLevel = 4;

        /// <summary>
        /// Where the tip of the cursor drawing points, in degrees clockwise from the right,
        /// as tools/arrows.py draws it.
        /// </summary>
        private const float CursorTip = 231;

        /// <summary>The needle's level as saved; 0 when it cannot be read.</summary>
        public static int Level(object saved) => saved is int level ? Math.Max(0, Math.Min(TopLevel, level)) : 0;

        /// <summary>The name of the drawing, without folder or extension.</summary>
        public static string Art(ArrowStyle style, int level) =>
            style == ArrowStyle.Cursor ? "cursor" : "needle_" + level;

        /// <summary>How far to turn the drawing so it points along a screen heading.</summary>
        public static float Turn(ArrowStyle style, float heading) =>
            style == ArrowStyle.Cursor ? heading - CursorTip : heading;

        /// <summary>The heading at which a drawing shows as it is, for the sample in the menu.</summary>
        public static float SampleHeading(ArrowStyle style) => style == ArrowStyle.Cursor ? CursorTip : 0;

        public static ArrowStyle Other(ArrowStyle style) =>
            style == ArrowStyle.Weapon ? ArrowStyle.Cursor : ArrowStyle.Weapon;
    }
}
