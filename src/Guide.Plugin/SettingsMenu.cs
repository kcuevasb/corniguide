using System.Collections.Generic;
using BepInEx.Configuration;
using Silksong.ModMenu.Elements;
using Silksong.ModMenu.Models;
using Silksong.ModMenu.Plugin;
using Silksong.ModMenu.Screens;

namespace Guide.Plugin
{
    /// <summary>The KEPA screen, listed under Options > Mods.</summary>
    internal sealed class SettingsMenu
    {
        private SelectableElement look;

        /// <summary>True while the player is on the panel style row, to show its preview.</summary>
        public bool ChoosingStyle =>
            look != null && look.Container != null && look.Container.activeInHierarchy && look.IsSelected;

        public AbstractMenuScreen Build(ConfigEntry<bool> enabled, ConfigEntry<PanelStyle> style)
        {
            var screen = new SimpleMenuScreen("KEPA");

            var guide = new ChoiceElement<bool>("Guía", ChoiceModels.ForBool("Desactivada", "Activada"),
                "Muestra la aguja y el objetivo");
            guide.SynchronizeWith(enabled);

            // Only one route exists so far.
            var route = new ChoiceElement<string>("Ruta", new List<string> { "Solo pasarlo" },
                "El 100 % llega pronto");

            var styles = new ChoiceElement<PanelStyle>("Estilo del panel",
                ChoiceModels.ForNamedValues(new[]
                {
                    (PanelStyle.Deseo, "Deseo"),
                    (PanelStyle.Discreto, "Discreto"),
                    (PanelStyle.Estandarte, "Estandarte")
                }),
                "Aspecto del cartel del objetivo");
            styles.SynchronizeWith(style);
            look = styles;

            screen.Add(guide);
            screen.Add(route);
            screen.Add(styles);
            return screen;
        }
    }
}
