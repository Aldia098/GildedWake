using System;
using System.Collections.Generic;
using System.Linq;

namespace Saucy;

public partial class PluginUI
{
    private const string TourTab = "集卡之旅###StarTour";
    private const string OpenTab = "公开赛###StarOpen";
    private const string CupTab = "幻卡对战室大赛###StarCup";
    private static string? TabFor(NavItem item, string race, string raising, string play, string decks)
        => item switch
        {
            NavItem.ChocoboBreeding => raising,
            NavItem.ChocoboRacing => race,
            NavItem.Deck => decks,
            NavItem.CardTour => TourTab,
            NavItem.OpenTournament => OpenTab,
            NavItem.BattlehallCup => CupTab,
            NavItem.TripleTriad => play,
            _ => null
        };

    // A route requests a screen, never an action. Only the explicit run buttons call module switches.
    private sealed class StarNavigation
    {
        private static readonly Dictionary<NavItem, StarEntry> ById = StarIndex.ToDictionary(x => x.Key);
        // Put system destinations on the same line as Home. This fits every standard link at the default size.
        public static readonly StarEntry[] Menu = [.. StarIndex.OrderBy(x => x.Group switch
        {
            "大厅" or "系统" => 0, "街机" => 1, "机遇任务" => 2, "其他游戏" => 3, "仙人彩" => 4,
            "九宫幻卡" => 5, _ => 6
        })];
        public static string Section(StarEntry entry) => entry.Group is "大厅" or "系统" ? "大厅与设置" : entry.Group;
        private static readonly Dictionary<string, StarEntry[]> Siblings = StarIndex.Where(x => x.Group is "街机" or "机遇任务" or "仙人彩" or "九宫幻卡")
            .GroupBy(x => x.Group).ToDictionary(x => x.Key, x => x.ToArray());
        public static StarEntry Find(NavItem key) => ById[key];
        public static NavItem Parent(NavItem key) => key switch
        {
            NavItem.ChocoboBreeding => NavItem.ChocoboRacing,
            NavItem.Deck or NavItem.CardTour or NavItem.OpenTournament or NavItem.BattlehallCup => NavItem.TripleTriad,
            _ => key
        };
        public static int AreaOf(NavItem key)
        {
            for (int i = 0; i < Areas.Length; i++)
                foreach (var link in Areas[i].Links)
                    if (link.Key == key) return i;
            return -1;
        }
        // Ordinal names keep old district IDs (for example "mahjong") distinct from route keys.
        private static readonly Dictionary<string, StarEntry> PinTargets = StarIndex
            .Where(entry => AreaOf(entry.Key) >= 0).ToDictionary(entry => entry.Key.ToString(), StringComparer.Ordinal);
        public static bool TryPin(string? id, out StarEntry entry)
            => PinTargets.TryGetValue(id ?? string.Empty, out entry!);
        public static string Symbol(StarEntry entry) => entry.Group is "大厅" or "开发" ? "seal" : entry.Art;
        private static readonly StarEntry[] RacePages = [Find(NavItem.ChocoboRacing), Find(NavItem.ChocoboBreeding)];
        private static readonly StarEntry[] PlanPages = [Find(NavItem.Timeline), Find(NavItem.GateRunner)];
        public static readonly StarEntry[] Events =
        [
            Find(NavItem.AirForceOne), Find(NavItem.SliceIsRight), Find(NavItem.AnyWayTheWindBlows),
            Find(NavItem.LeapOfFaith), Find(NavItem.Cliffhanger)
        ];
        public static StarEntry[] Nearby(NavItem key) => key switch
        {
            NavItem.ChocoboRacing or NavItem.ChocoboBreeding => RacePages,
            NavItem.Timeline or NavItem.GateRunner => PlanPages,
            _ => Siblings.TryGetValue(Find(key).Group, out var items) ? items : []
        };

        // The host keeps one page per module. The guide keeps the user’s exact destination,
        // including when a favourite is opened before the tab has ever been drawn.
        private NavItem leaf = NavItem.Home;
        public NavItem LastEvent { get; private set; } = NavItem.AirForceOne;
        public NavItem Select(NavItem key)
        {
            leaf = key;
            int area = AreaOf(key);
            if (area >= 0) Area = area;
            if (Events.Any(e => e.Key == key)) LastEvent = key;
            return Parent(key);
        }
        public NavItem Selected(NavItem page) => Parent(leaf) == page ? leaf : page;
        public static bool Match(StarEntry route, string text, bool debug)
        {
            if (!debug && route.Key == NavItem.Debug) return false;
            text = text.Trim();
            return text.Length == 0 || route.Label.Contains(text, StringComparison.OrdinalIgnoreCase)
                || route.Aliases.Contains(text, StringComparison.OrdinalIgnoreCase)
                || route.Group.Contains(text, StringComparison.OrdinalIgnoreCase)
                || route.Key.ToString().Contains(text, StringComparison.OrdinalIgnoreCase);
        }
        public static string StarName(NavItem key) => key switch
        {
            NavItem.ChocoboRacing => "比赛",
            NavItem.ChocoboBreeding => "培养",
            NavItem.TripleTriad => "对战",
            NavItem.GateRunner => "巡回安排",
            _ => Find(key).Label
        };
        public bool Library;
        public bool Minimized;
        public bool CloseWindow;
        public int Area;
        public string Query = string.Empty;
        public bool Focus;
        public NavItem? Requested;
        public bool ToggleTour;
        public bool Stop;
        public bool PinsChanged;
        public void Close()
        {
            Library = Focus = false;
            Query = string.Empty;
            Requested = null;
        }
        public void ShowLibrary()
        {
            Close();
            Library = Focus = true;
        }
        public void BeginFrame()
        {
            Requested = null;
            CloseWindow = ToggleTour = Stop = PinsChanged = false;
        }
    }
}
