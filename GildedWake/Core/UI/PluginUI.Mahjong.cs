using Lumina.Excel.Sheets;
using Saucy.Mahjong;
using Saucy.Resources.Games;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Saucy;

public partial class PluginUI
{
    private static List<(uint Id, string Name)>? mahjongSources;

    private static MahjongSettings MahjongCfg => C.Mahjong;

    private static List<(uint Id, string Name)> MahjongSourceList()
    {
        var names = Svc.Data.GetExcelSheet<EObjName>();
        List<(uint Id, string Name)> list =
        [
            .. new[] { MahjongSources.NoviceTable, MahjongSources.IntermediateTable, MahjongSources.AdvancedTable }
                .Select(id => (id, Capitalize(names.GetRowOrDefault(id)?.Singular.ToString() ?? id.ToString())))
        ];
        list.AddRange(Svc.Data.GetExcelSheet<ContentFinderCondition>()
            .Where(row => row.TerritoryType.RowId == MahjongSources.DutyTerritory && row.Name.ToString().Length > 0)
            .Select(row => (row.RowId, Capitalize(row.Name.ToString()))));
        return list;
    }

    private static string Capitalize(string text) => text.Length == 0 ? text : char.ToUpper(text[0], CultureInfo.CurrentCulture) + text[1..];

    private void DrawMahjong(NavItem page)
    {
        var cfg = MahjongCfg;
        var sources = mahjongSources ??= MahjongSourceList();
        var current = sources.FirstOrDefault(s => s.Id == cfg.Source).Name ?? cfg.Source.ToString();
        var table = new Pick(current, sources.Select(s => s.Name).ToArray(),
            i => { cfg.Source = sources[i].Id; C.Save(); });
        int mode = cfg.StopByTime ? 2 : cfg.WinsOnly ? 1 : 0;
        var stop = Options(mode, ["完成指定局数", "获得指定次数的第一名", "达到指定时长"], i =>
        {
            cfg.StopByTime = i == 2;
            cfg.WinsOnly = i == 1;
        });
        var log = C.SessionStats;
        var record = log.MahjongMatches == 0 ? "" : $"本次已玩 {log.MahjongMatches:N0} 局    第一名 {log.MahjongWins:N0} 次";
        string? status = MahjongSession.IsEnabled ? Loc.T(MahjongSession.Status) + " · " + (cfg.StopByTime
            ? $"还剩 {MahjongSession.MinutesLeft} 分钟"
            : $"还剩 {MahjongSession.RemainingMatches} {(cfg.WinsOnly ? "次第一名" : "局")}") : null;
        if (C.ShowDebugUi && MahjongSession.IsEnabled && MahjongAutoPlay.LastDecision.Length > 0)
            status += " · " + MahjongAutoPlay.LastDecision;
        _view!.MahjongPage(SessionFor(page, "开始对局", record, cfg.StopByTime ? 0 : cfg.MatchCount, status),
            new(table, stop, mode, cfg.StopByTime ? Limit(cfg.MinutesToPlay, 1, 1440, n => cfg.MinutesToPlay = n)
                : Limit(cfg.MatchCount, 1, MaxCount, n => cfg.MatchCount = n),
                Setting(cfg.ResetLowRating, on => cfg.ResetLowRating = on, GamesStrings.ResetLowRatingHelp)));
    }
}
