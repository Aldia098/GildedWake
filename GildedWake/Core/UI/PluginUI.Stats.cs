using Saucy.Resources.Stats;
using Saucy.Resources.Triad;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Saucy;

public partial class PluginUI
{
    private void DrawStatsTab() => _view!.StatsPage(new(_banner.Mgp, C.SessionStats, C.Stats, ReadReports, total =>
    {
        if (total)
        {
            C.Stats = new();
            C.Save();
        }
        else
        {
            C.SessionStats = new();
            C.SessionStartTime = DateTime.UtcNow;
            StatsSessionClock.ResetAll();
        }
    }));

    private static Report[] ReadReports(Stats s)
    {
        List<Report> list = [];
        bool session = ReferenceEquals(s, C.SessionStats);
        void ReportFor(NavItem page, int count, long mgp, double hours, params (string Title, string Value)[] extra)
        {
            if (count == 0 && mgp == 0 && page != NavItem.TripleTriad) return;
            List<(string, string)> fields = [("局数", count.ToString("N0")), ("金碟币", mgp.ToString("N0"))];
            fields.AddRange(extra);
            if (session && hours > 0)
            {
                fields.Add(("每小时局数", $"{count / hours:N0}"));
                if (mgp > 0) fields.Add(("每小时金碟币", $"{mgp / hours:N0}"));
                if (page == NavItem.KeyboundBrawler) fields.Add(("每小时魔光币", $"{s.BrawlerMGC / hours:N0}"));
                if (page == NavItem.Mahjong) fields.Add(("每小时第一名", $"{s.MahjongWins / hours:N0}"));
            }
            list.Add(new(page, count, mgp, [.. fields]));
        }
        if (s.GamesPlayedWithSaucy > 0 || s.MGPWon > 0 || s.CardsWon.Count > 0)
        {
            var rival = s.NPCsPlayed.OrderByDescending(kv => kv.Value).FirstOrDefault();
            var card = s.CardsWon.OrderByDescending(kv => kv.Value).FirstOrDefault();
            long resale = s.CardsWon.Sum(kv => (long)(GameCardDB.Get().FindById((int)kv.Key)?.SaleValue ?? 0) * kv.Value);
            string? name = card.Value == 0 ? null : TriadCardDB.Get().FindById((int)card.Key)?.Name ?? Loc.Format(TriadStrings.CardX, card.Key);
            ReportFor(NavItem.TripleTriad, s.GamesPlayedWithSaucy, s.MGPWon, StatsSessionClock.GetTriadElapsedHours(),
                ("胜 / 负 / 平", $"{s.GamesWonWithSaucy} / {s.GamesLostWithSaucy} / {s.GamesDrawnWithSaucy}"),
                ("获得卡牌", $"{s.CardsDroppedWithSaucy:N0} 张"), ("卡牌出售估值", $"{resale:N0}"),
                ("对战最多的对手", rival.Value == 0 ? "—" : $"{rival.Key} ({rival.Value:N0})"),
                ("获得最多的卡牌", name == null ? "—" : $"{name} ({card.Value:N0})"));
        }
        ReportFor(NavItem.OpenTournament, s.TournamentsPlayed, s.TournamentMGP, 0,
            ("第一名", s.TournamentFirstPlaces.ToString("N0")), ("前三名", s.TournamentTopThrees.ToString("N0")));
        ReportFor(NavItem.BattlehallCup, s.CupMatches, 0, 0, ("胜场", $"{s.CupWins:N0}"), ("积分", $"{s.CupPoints:N0}"));
        ReportFor(NavItem.CuffACur, s.CuffGamesPlayed, s.CuffMGP, StatsSessionClock.GetCuffElapsedHours(),
            (StatsStrings.Bruisings, $"{s.CuffBruisings:N0}"), (StatsStrings.Punishings, $"{s.CuffPunishings:N0}"),
            (StatsStrings.Brutals, $"{s.CuffBrutals:N0}"));
        ReportFor(NavItem.OutOnALimb, s.LimbGamesPlayed, s.LimbMGP, StatsSessionClock.GetLimbElapsedHours());
        ReportFor(NavItem.FinerMiner, s.MinerGamesPlayed, s.MinerMGP, StatsSessionClock.GetMinerElapsedHours());
        ReportFor(NavItem.CrystalTowerStriker, s.StrikerGamesPlayed, s.StrikerMGP, StatsSessionClock.GetMachineElapsedHours(GoldSaucerArcadeMachine.Striker));
        ReportFor(NavItem.MonsterToss, s.TossGamesPlayed, s.TossMGP, StatsSessionClock.GetMachineElapsedHours(GoldSaucerArcadeMachine.Toss));
        ReportFor(NavItem.MooglesPaw, s.PawGamesPlayed, s.PawMGP, StatsSessionClock.GetMachineElapsedHours(GoldSaucerArcadeMachine.Paw));
        ReportFor(NavItem.AirForceOne, s.AirForceGamesPlayed, s.AirForceMGP, StatsSessionClock.GetAirForceElapsedHours());
        ReportFor(NavItem.KeyboundBrawler, s.BrawlerGamesPlayed, s.BrawlerMGP, StatsSessionClock.GetBrawlerElapsedHours(),
            ("魔光币", $"{s.BrawlerMGC:N0}"));
        ReportFor(NavItem.Mahjong, s.MahjongMatches, 0, StatsSessionClock.GetMahjongElapsedHours(),
            ("第一名", $"{s.MahjongWins:N0}"));
        ReportFor(NavItem.ChocoboRacing, s.ChocoboRacesRun, s.ChocoboRaceMGP, StatsSessionClock.GetChocoboRacingElapsedHours(),
            ("胜场", $"{s.ChocoboRaceWins:N0}"));
        if (s.SpentGil > 0 || s.SpentMgp > 0)
            list.Add(new(NavItem.ChocoboBreeding, 0, -s.SpentMgp, [("金碟币", $"-{s.SpentMgp:N0}"), ("金币", $"-{s.SpentGil:N0}")]));
        return [.. list.OrderByDescending(row => row.Earnings)];
    }
}
