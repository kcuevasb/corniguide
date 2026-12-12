using System.Collections.Generic;
using BepInEx.Configuration;
using Guide.Core;
using Silksong.ModMenu.Elements;
using Silksong.ModMenu.Models;
using Silksong.ModMenu.Plugin;
using Silksong.ModMenu.Screens;

namespace Guide.Plugin
{
    /// <summary>What the guide takes the player to.</summary>
    internal enum RouteMode
    {
        Story,
        Masks,
        Spools,
        Tools,
        All,
        Fish
    }

    /// <summary>The Shakraguide screen, listed under Options > Mods.</summary>
    internal sealed class SettingsMenu
    {
        private SelectableElement look, pointer;

        /// <summary>True while the player is on the panel style row, to show its preview.</summary>
        public bool ChoosingStyle => IsOn(look);

        /// <summary>True while the player is on the arrow row, to show its preview.</summary>
        public bool ChoosingArrow => IsOn(pointer);

        private static bool IsOn(SelectableElement row) =>
            row != null && row.Container != null && row.Container.activeInHierarchy && row.IsSelected;

        public AbstractMenuScreen Build(ConfigEntry<bool> enabled, ConfigEntry<PanelStyle> style,
            ConfigEntry<GuideLanguage> language, ConfigEntry<ArrowStyle> arrow, ConfigEntry<RouteMode> routeMode,
            Texts texts)
        {
            var screen = new SimpleMenuScreen("Shakraguide");

            var guide = new ChoiceElement<bool>(texts.Guide, ChoiceModels.ForBool(texts.Off, texts.On),
                texts.GuideHelp);
            guide.SynchronizeWith(enabled);

            var route = new ChoiceElement<RouteMode>(texts.Route,
                ChoiceModels.ForNamedValues(new[]
                {
                    (RouteMode.Story, texts.StoryOnly),
                    (RouteMode.Masks, texts.OnlyMasks),
                    (RouteMode.Spools, texts.OnlySpools),
                    (RouteMode.Tools, texts.OnlyTools),
                    (RouteMode.All, texts.Everything),
                    (RouteMode.Fish, texts.OnlyFish)
                }),
                texts.RouteHelp);
            route.SynchronizeWith(routeMode);

            var styles = new ChoiceElement<PanelStyle>(texts.Style,
                ChoiceModels.ForNamedValues(new[]
                {
                    (PanelStyle.Deseo, texts.Wish),
                    (PanelStyle.Discreto, texts.Subtle),
                    (PanelStyle.Estandarte, texts.Banner)
                }),
                texts.StyleHelp);
            styles.SynchronizeWith(style);
            look = styles;

            var languages = new ChoiceElement<GuideLanguage>(texts.LanguageName,
                ChoiceModels.ForNamedValues(new[]
                {
                    (GuideLanguage.Auto, texts.Automatic),
                    (GuideLanguage.Spanish, "Español"),
                    (GuideLanguage.English, "English"),
                    (GuideLanguage.Chinese, "中文")
                }),
                texts.LanguageHelp);
            languages.SynchronizeWith(language);

            var arrows = new ChoiceElement<ArrowStyle>(texts.Pointer,
                ChoiceModels.ForNamedValues(new[]
                {
                    (ArrowStyle.Weapon, texts.Needle),
                    (ArrowStyle.Cursor, texts.Cursor)
                }),
                texts.PointerHelp);
            arrows.SynchronizeWith(arrow);
            pointer = arrows;

            screen.Add(guide);
            screen.Add(languages);
            screen.Add(route);
            screen.Add(styles);
            screen.Add(arrows);
            return screen;
        }
    }
}
