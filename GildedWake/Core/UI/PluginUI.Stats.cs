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
        return ProjectReports(s, ReferenceEquals(s, C.SessionStats) ? ElapsedHours : null, GameDetails);

        void GameDetails(NavItem page, List<(string, string)> fields)
        {
            switch (page)
            {
                case NavItem.TripleTriad:
                    var rival = s.NPCsPlayed.OrderByDescending(kv => kv.Value).FirstOrDefault();
                    var card = s.CardsWon.OrderByDescending(kv => kv.Value).FirstOrDefault();
                    long resale = s.CardsWon.Sum(kv => (long)(GameCardDB.Get().FindById((int)kv.Key)?.SaleValue ?? 0) * kv.Value);
                    string? name = card.Value == 0 ? null : TriadCardDB.Get().FindById((int)card.Key)?.Name ?? Loc.Format(TriadStrings.CardX, card.Key);
                    fields.Add(("胜 / 负 / 平", $"{s.GamesWonWithSaucy} / {s.GamesLostWithSaucy} / {s.GamesDrawnWithSaucy}"));
                    fields.Add(("获得卡牌", $"{s.CardsDroppedWithSaucy:N0} 张"));
                    fields.Add(("卡牌出售估值", $"{resale:N0}"));
                    fields.Add(("对战最多的对手", rival.Value == 0 ? "—" : $"{rival.Key} ({rival.Value:N0})"));
                    fields.Add(("获得最多的卡牌", name == null ? "—" : $"{name} ({card.Value:N0})"));
                    break;
                case NavItem.OpenTournament:
                    fields.Add(("第一名", s.TournamentFirstPlaces.ToString("N0")));
                    fields.Add(("前三名", s.TournamentTopThrees.ToString("N0")));
                    break;
                case NavItem.BattlehallCup:
                    fields.Add(("胜场", $"{s.CupWins:N0}"));
                    fields.Add(("积分", $"{s.CupPoints:N0}"));
                    break;
                case NavItem.CuffACur:
                    fields.Add((StatsStrings.Bruisings, $"{s.CuffBruisings:N0}"));
                    fields.Add((StatsStrings.Punishings, $"{s.CuffPunishings:N0}"));
                    fields.Add((StatsStrings.Brutals, $"{s.CuffBrutals:N0}"));
                    break;
                case NavItem.KeyboundBrawler: fields.Add(("魔光币", $"{s.BrawlerMGC:N0}")); break;
                case NavItem.Mahjong: fields.Add(("第一名", $"{s.MahjongWins:N0}")); break;
                case NavItem.ChocoboRacing: fields.Add(("胜场", $"{s.ChocoboRaceWins:N0}")); break;
            }
        }
    }

    private static double ElapsedHours(NavItem item) => item switch
    {
        NavItem.TripleTriad => StatsSessionClock.GetTriadElapsedHours(),
        NavItem.CuffACur => StatsSessionClock.GetCuffElapsedHours(),
        NavItem.OutOnALimb => StatsSessionClock.GetLimbElapsedHours(),
        NavItem.FinerMiner => StatsSessionClock.GetMinerElapsedHours(),
        NavItem.CrystalTowerStriker => StatsSessionClock.GetMachineElapsedHours(GoldSaucerArcadeMachine.Striker),
        NavItem.MonsterToss => StatsSessionClock.GetMachineElapsedHours(GoldSaucerArcadeMachine.Toss),
        NavItem.MooglesPaw => StatsSessionClock.GetMachineElapsedHours(GoldSaucerArcadeMachine.Paw),
        NavItem.AirForceOne => StatsSessionClock.GetAirForceElapsedHours(),
        NavItem.KeyboundBrawler => StatsSessionClock.GetBrawlerElapsedHours(),
        NavItem.Mahjong => StatsSessionClock.GetMahjongElapsedHours(),
        NavItem.ChocoboRacing => StatsSessionClock.GetChocoboRacingElapsedHours(),
        _ => 0
    };
}
