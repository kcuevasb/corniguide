using System;
using System.Linq;

namespace Guide.Core
{
    public enum GuideLanguage
    {
        Auto,
        Spanish,
        English,
        Chinese
    }

    /// <summary>Every phrase the player reads that does not come from the objective list.</summary>
    public sealed class Texts
    {
        public string Code;

        // Guidance.
        public string Complete, NoRoute, Before, Here, InArea, Then;
        public string Boss, Lever, Lock, Blockade, Fight, Something;

        // Panel.
        public string NextObjective, Done, LoadError, CheckLog, OtherWay, BackToFight;

        // Collecting.
        public string MaskShard, SpoolFragment, Tool, NothingLeft, NotAllListed, NothingInReach, RoomsLeft, OneRoomLeft, InThisRoom;
        public string OnlyMasks, OnlySpools, OnlyTools, Everything;

        // Fish.
        public string OnlyFish, FishTitle, FishCount, FishMissingLead, FishAndMore, FishAll;

        /// <summary>"Missing: Deep (2), Marsh (1)": the zones that still hold missing fish, the fullest first.</summary>
        public string FishMissingByZone(FishCount count, int show, Func<FishEntry, string> label)
        {
            var zones = count.Missing.Where(fish => fish.Region != "" || fish.Zone != "")
                .GroupBy(fish => fish.Region != "" ? fish.Region : fish.Zone)
                .OrderByDescending(group => group.Count()).ThenBy(group => group.Key).ToList();
            var shown = zones.Take(show).Select(group => label(group.First()) + " (" + group.Count() + ")").ToList();
            var rest = zones.Count - shown.Count;
            var list = rest > 0 ? string.Format(FishAndMore, string.Join(", ", shown), rest) : string.Join(", ", shown);
            return string.Format(FishMissingLead, list);
        }

        /// <summary>"Missing: a, b and 3 more", naming at most <paramref name="show"/> fish.</summary>
        public string FishMissing(FishCount count, Func<FishEntry, string> name, int show)
        {
            var shown = count.Missing.Take(show).Select(name).ToList();
            var rest = count.Missing.Count - shown.Count;
            var list = rest > 0 ? string.Format(FishAndMore, string.Join(", ", shown), rest) : string.Join(", ", shown);
            return string.Format(FishMissingLead, list);
        }

        // Settings screen.
        public string Guide, Off, On, GuideHelp, Route, StoryOnly, RouteHelp, Style, StyleHelp;
        public string Wish, Subtle, Banner, LanguageName, Automatic, LanguageHelp;
        public string Pointer, PointerHelp, Needle, Cursor;

        public static readonly Texts Spanish = new Texts
        {
            Code = "es",
            Complete = "Sin más objetivos", NoRoute = "Sin ruta conocida", Before = "Antes: {0}{1}",
            Here = " aquí", InArea = " en {0}", Then = "Para: {0}",
            Boss = "jefe", Lever = "palanca", Lock = "cerradura", Blockade = "bloqueo", Fight = "combate",
            Something = "algo pendiente",
            NextObjective = "Siguiente objetivo", Done = "hecho", LoadError = "Error al cargar",
            CheckLog = "Mira el registro de BepInEx",
            OtherWay = "otro camino sin ese combate", BackToFight = "volver al combate",
            MaskShard = "Fragmento de máscara", SpoolFragment = "Fragmento de carrete", Tool = "Herramienta",
            NothingLeft = "Nada más que pueda señalarte",
            NotAllListed = "Puede faltar alguno sin sala conocida (tiendas, carreras, misiones)", NothingInReach = "Nada a tu alcance por ahora",
            OnlyMasks = "Solo máscaras", OnlySpools = "Solo carretes", OnlyTools = "Solo herramientas",
            Everything = "Todo lo señalable",
            OnlyFish = "Solo peces", FishTitle = "Peces", FishCount = "{0} de {1}", FishMissingLead = "Faltan: {0}",
            FishAndMore = "{0} y {1} más", FishAll = "Los tienes todos",
            RoomsLeft = "{0} salas", OneRoomLeft = "1 sala", InThisRoom = "en esta sala",
            Guide = "Guía", Off = "Desactivada", On = "Activada", GuideHelp = "Muestra la aguja y el objetivo",
            Route = "Ruta", StoryOnly = "Solo pasarlo", RouteHelp = "El 100 % llega pronto",
            Style = "Estilo del panel", StyleHelp = "Aspecto del cartel del objetivo",
            Wish = "Deseo", Subtle = "Discreto", Banner = "Estandarte",
            LanguageName = "Idioma", Automatic = "El del juego", LanguageHelp = "Idioma de la aguja y el objetivo",
            Pointer = "Flecha", PointerHelp = "La aguja cambia al mejorar la tuya",
            Needle = "Aguja", Cursor = "Cursor"
        };

        public static readonly Texts English = new Texts
        {
            Code = "en",
            Complete = "No more objectives", NoRoute = "No known route", Before = "First: {0}{1}",
            Here = " here", InArea = " in {0}", Then = "Then: {0}",
            Boss = "boss", Lever = "lever", Lock = "lock", Blockade = "blockade", Fight = "fight",
            Something = "something pending",
            NextObjective = "Next objective", Done = "done", LoadError = "Failed to load",
            CheckLog = "See the BepInEx log",
            OtherWay = "another way without that fight", BackToFight = "back to the fight",
            MaskShard = "Mask shard", SpoolFragment = "Spool fragment", Tool = "Tool",
            NothingLeft = "Nothing more I can point you to",
            NotAllListed = "Some may still be missing with no known room (shops, races, quests)", NothingInReach = "Nothing within reach for now",
            OnlyMasks = "Only masks", OnlySpools = "Only spools", OnlyTools = "Only tools",
            Everything = "Everything listed",
            OnlyFish = "Only fish", FishTitle = "Fish", FishCount = "{0} of {1}", FishMissingLead = "Missing: {0}",
            FishAndMore = "{0} and {1} more", FishAll = "You have them all",
            RoomsLeft = "{0} rooms", OneRoomLeft = "1 room", InThisRoom = "in this room",
            Guide = "Guide", Off = "Off", On = "On", GuideHelp = "Shows the needle and the objective",
            Route = "Route", StoryOnly = "Story only", RouteHelp = "100 % is coming",
            Style = "Panel style", StyleHelp = "Look of the objective panel",
            Wish = "Wish", Subtle = "Subtle", Banner = "Banner",
            LanguageName = "Language", Automatic = "Game language", LanguageHelp = "Language of the needle and objective",
            Pointer = "Arrow", PointerHelp = "The needle changes as yours improves",
            Needle = "Needle", Cursor = "Cursor"
        };

        public static readonly Texts Chinese = new Texts
        {
            Code = "zh",
            Complete = "没有更多目标", NoRoute = "没有已知路线", Before = "先完成：{0}{1}",
            Here = "（此处）", InArea = "（{0}）", Then = "之后：{0}",
            Boss = "首领战", Lever = "拉杆", Lock = "锁", Blockade = "障碍", Fight = "战斗",
            Something = "待办事项",
            NextObjective = "下一个目标", Done = "已完成", LoadError = "加载失败",
            CheckLog = "请查看 BepInEx 日志",
            OtherWay = "绕开这场战斗", BackToFight = "回到这场战斗",
            MaskShard = "面具碎片", SpoolFragment = "丝线卷轴碎片", Tool = "工具",
            NothingLeft = "没有我能指给你的物品了",
            NotAllListed = "可能还缺少一些没有已知房间的（商店、比赛、任务）", NothingInReach = "目前无法到达任何物品",
            OnlyMasks = "仅面具碎片", OnlySpools = "仅卷轴碎片", OnlyTools = "仅工具",
            Everything = "全部已列出的",
            OnlyFish = "仅鱼类", FishTitle = "鱼", FishCount = "{0} / {1}", FishMissingLead = "缺少：{0}",
            FishAndMore = "{0} 以及另外 {1} 种", FishAll = "已全部集齐",
            RoomsLeft = "{0} 个房间", OneRoomLeft = "1 个房间", InThisRoom = "就在此房间",
            Guide = "指引", Off = "关闭", On = "开启", GuideHelp = "显示织针和目标",
            Route = "路线", StoryOnly = "仅通关", RouteHelp = "全收集路线即将推出",
            Style = "面板样式", StyleHelp = "目标面板的外观",
            Wish = "祈愿", Subtle = "简洁", Banner = "旗帜",
            LanguageName = "语言", Automatic = "跟随游戏", LanguageHelp = "指引使用的语言",
            Pointer = "指针样式", PointerHelp = "织针会随你的织针升级而改变",
            Needle = "织针", Cursor = "鼠标指针"
        };

        /// <summary>The chosen language; Auto follows the game's code and falls back to English.</summary>
        public static Texts For(GuideLanguage chosen, string gameCode)
        {
            switch (chosen)
            {
                case GuideLanguage.Spanish: return Spanish;
                case GuideLanguage.English: return English;
                case GuideLanguage.Chinese: return Chinese;
                default:
                    var code = gameCode ?? "";
                    if (code.StartsWith("ES", StringComparison.Ordinal)) return Spanish;
                    return code.StartsWith("ZH", StringComparison.Ordinal) ? Chinese : English;
            }
        }
    }
}
