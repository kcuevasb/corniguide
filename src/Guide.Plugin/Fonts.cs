using UnityEngine;

namespace Guide.Plugin
{
    /// <summary>
    /// The mod's two fonts. Asking the system for a font is slow the first time, so each is
    /// made once, when the game starts behind its splash, and shared from then on.
    /// </summary>
    internal static class Fonts
    {
        private static Font serif, title;

        /// <summary>The panel's text; the last two names supply Chinese characters.</summary>
        public static Font Serif =>
            serif != null ? serif : serif = Font.CreateDynamicFontFromOSFont(
                new[] { "Palatino Linotype", "Georgia", "Microsoft YaHei", "SimSun" }, 20);

        /// <summary>The name on the title screen, a close match to Team Cherry's.</summary>
        public static Font Title =>
            title != null ? title : title = Font.CreateDynamicFontFromOSFont(
                new[] { "Calibri", "Carlito", "Segoe UI", "Arial" }, 40);
    }
}
