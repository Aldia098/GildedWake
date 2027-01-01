using System;
using System.Collections.Generic;
using System.Linq;
using Source = Saucy.Stats.Source;

namespace Saucy;

public partial class PluginUI
{
    private sealed record Report(string Id, string Name, int Games, string CountUnit, long Earnings, long Fees, long Gil,
        (string Title, string Value)[] Details)
    {
        internal double Share(long income) => income > 0 ? Earnings * 100d / income : 0;
        internal string Amount => Earnings > 0 ? $"+{Earnings:N0} 金碟币" :
            Fees > 0 ? $"-{Fees:N0} 金碟币" : Gil > 0 ? $"-{Gil:N0} 金币" : "暂无收入";
    }

    private static Source? WalletActivity(NavItem page) => page switch
    {
        NavItem.SliceIsRight => Source.Slice,
        NavItem.AnyWayTheWindBlows => Source.Wind,
        NavItem.LeapOfFaith => Source.Leap,
        NavItem.Cliffhanger => Source.Rescue,
        NavItem.MiniCactpot => Source.Mini,
        NavItem.JumboCactpot => Source.Jumbo,
        NavItem.Mahjong => Source.Mahjong,
        NavItem.BattlehallCup => Source.Cup,
        NavItem.TripleTriad => Source.Triad,
        NavItem.CuffACur => Source.Cuff,
        NavItem.OutOnALimb => Source.Limb,
        NavItem.FinerMiner => Source.Miner,
        NavItem.CrystalTowerStriker => Source.Striker,
        NavItem.MonsterToss => Source.Toss,
        NavItem.MooglesPaw => Source.Paw,
        _ => null
    };

    private static Report[] ProjectReports(Stats s, Func<NavItem, double>? elapsed = null,
        Action<NavItem, List<(string, string)>>? gameDetails = null)
    {
        List<Report> list = [];
        void Add(NavItem? page, int games = 0, long income = 0, Source? other = null)
        {
            var source = page is { } key ? WalletActivity(key) : other;
            var activity = source is { } id ? s.For(id) : default;
            games += activity.Games;
            income += activity.Income;
            long fees = page == NavItem.ChocoboBreeding ? s.BreedingMgp : activity.Spent;
            long gil = page == NavItem.ChocoboBreeding ? s.SpentGil : 0;
            if (games == 0 && income == 0 && fees == 0 && gil == 0 &&
                !(page == NavItem.TripleTriad && s.CardsWon.Count > 0)) return;

            var unit = source is Source.Mini or Source.Jumbo ? "张" : "局";
            List<(string, string)> fields = [];
            if (games > 0) fields.Add((unit == "张" ? "购券张数" : "局数", games.ToString("N0")));
            if (income > 0) fields.Add(("金碟币收入", income.ToString("N0")));
            if (fees > 0) fields.Add(("金碟币支出", fees.ToString("N0")));
            if (fees > 0 && income > 0) fields.Add(("金碟币净变化", (income - fees).ToString("+#,0;-#,0;0")));
            if (gil > 0) fields.Add(("金币支出", gil.ToString("N0")));
            if (page is { } item)
            {
                gameDetails?.Invoke(item, fields);
                if (elapsed?.Invoke(item) is > 0 and var hours)
                {
                    fields.Add(("每小时局数", $"{games / hours:N0}"));
                    if (income > 0) fields.Add(("每小时金碟币", $"{income / hours:N0}"));
                    if (page == NavItem.KeyboundBrawler) fields.Add(("每小时魔光币", $"{s.BrawlerMGC / hours:N0}"));
                    if (page == NavItem.Mahjong) fields.Add(("每小时第一名", $"{s.MahjongWins / hours:N0}"));
                }
            }
            string name = page is { } p ? StarNavigation.Find(p).Label : Stats.Title(other!.Value);
            list.Add(new("Report" + (page?.ToString() ?? other.ToString()), name, games, unit, income, fees, gil, [.. fields]));
        }

        Add(NavItem.TripleTriad, s.GamesPlayedWithSaucy, s.MGPWon);
        Add(NavItem.OpenTournament, s.TournamentsPlayed, s.TournamentMGP);
        Add(NavItem.BattlehallCup, s.CupMatches);
        Add(null, other: Source.Cards);
        Add(NavItem.CuffACur, s.CuffGamesPlayed, s.CuffMGP);
        Add(NavItem.OutOnALimb, s.LimbGamesPlayed, s.LimbMGP);
        Add(NavItem.FinerMiner, s.MinerGamesPlayed, s.MinerMGP);
        Add(NavItem.CrystalTowerStriker, s.StrikerGamesPlayed, s.StrikerMGP);
        Add(NavItem.MonsterToss, s.TossGamesPlayed, s.TossMGP);
        Add(NavItem.MooglesPaw, s.PawGamesPlayed, s.PawMGP);
        Add(NavItem.AirForceOne, s.AirForceGamesPlayed, s.AirForceMGP);
        Add(NavItem.SliceIsRight);
        Add(NavItem.AnyWayTheWindBlows);
        Add(NavItem.Cliffhanger);
        Add(NavItem.LeapOfFaith);
        Add(NavItem.MiniCactpot);
        Add(NavItem.JumboCactpot);
        Add(NavItem.KeyboundBrawler, s.BrawlerGamesPlayed, s.BrawlerMGP);
        Add(NavItem.Mahjong, s.MahjongMatches);
        Add(NavItem.ChocoboRacing, s.ChocoboRacesRun, s.ChocoboRaceMGP);
        Add(NavItem.ChocoboBreeding);
        Add(null, other: Source.Verminion);
        return [.. list.OrderByDescending(row => row.Earnings)];
    }
}
