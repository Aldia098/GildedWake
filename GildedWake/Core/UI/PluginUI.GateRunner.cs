using Saucy.Resources.Games;
using Saucy.Resources.Triad;
using System;
using System.Linq;

namespace Saucy;

public partial class PluginUI
{
    private void DrawStarryTour()
    {
        var plan = C.GoldSaucerGates;
        var entries = plan.BetweenGatesGames;
        var guide = _view!;
        guide.TourBill = PrintTourBill();
        bool running = StarEnabled(NavItem.GateRunner);
        bool IsOn(NavItem item) => item switch
        {
            NavItem.LeapOfFaith => plan.LeapOnTour,
            NavItem.Cliffhanger => plan.RescueOnTour,
            _ => ArrivalKey(item) is { } gate && GoldSaucerGateRunner.OnItinerary(gate)
        };
        void Set(NavItem item, bool value)
        {
            if (item == NavItem.LeapOfFaith) plan.LeapOnTour = value;
            else if (item == NavItem.Cliffhanger) plan.RescueOnTour = value;
            else if (ArrivalKey(item) is { } gate) GoldSaucerGateRunner.SetItinerary(gate, value);
            C.Save();
        }
        FillerRow Row(int index)
        {
            var entry = entries[index];
            var key = RibbonFromFiller(entry.Game);
            string label = key.HasValue ? StarNavigation.Find(key.Value).Label : BetweenGatesList.GetName(entry.Game);
            string count = entry.Goal <= 0 ? "不限次数" : $"{entry.Goal} 次";
            string note = entry.Game switch
            {
                BetweenGatesActivity.ChocoboBreeding => "按赛鸟培养设置执行",
                BetweenGatesActivity.ChocoboRacing when entry.RankGoal > 0 => $"{count}  ·  到 {entry.RankGoal} 级停止",
                BetweenGatesActivity.MiniCactpot => "每日刮奖",
                BetweenGatesActivity.JumboCactpot => "每周选号",
                BetweenGatesActivity.TripleTriad =>
                    $"{GetTriadNpcName(BetweenGatesList.FindTriadNpc(entry)) ?? GamesStrings.ChooseAnOpponent}  ·  " +
                    (entry.UntilAllCards ? "集齐卡牌" : count),
                _ => count
            };
            if (GoldSaucerGateRunner.IsRunning && BetweenGatesList.Describe(entry) is { Length: > 0 } state)
                note += "  ·  " + state;
            bool editable = !BetweenGatesList.IsCactpot(entry) && entry.Game != BetweenGatesActivity.ChocoboBreeding;
            return new(entry, key, label, note, editable);
        }

        void Add(NavItem item)
        {
            if (!Enum.TryParse<BetweenGatesActivity>(item.ToString(), out var activity) || activity == BetweenGatesActivity.Idle) return;
            entries.Add(new() { Game = activity });
            C.Save();
        }
        void Change(int index, FillerAction action)
        {
            if ((uint)index >= entries.Count) return;
            if (action == FillerAction.Remove) entries.RemoveAt(index);
            else
            {
                int target = index + (action == FillerAction.Up ? -1 : 1);
                if ((uint)target >= entries.Count) return;
                (entries[index], entries[target]) = (entries[target], entries[index]);
            }
            C.Save();
        }
        guide.TourPage(new(running, Setting(RaceCfg.GatesWhileWaiting, on => RaceCfg.GatesWhileWaiting = on),
            IsOn, Set, Setting(plan.RetainerBellTrips, on => plan.RetainerBellTrips = on, GamesStrings.BellTripHelp),
            Setting(plan.JoinOpenTournaments, on => plan.JoinOpenTournaments = on, GamesStrings.JoinOpenTournamentsHelp),
            Setting(C.SellSpareTriadCards, on => C.SellSpareTriadCards = on, TriadStrings.OpenCardPacksAndSellSpareCardsHelp),
            Setting(plan.UseVipCards, on => plan.UseVipCards = on, GamesStrings.UseVipCardsHelp),
            running ? new(GoldSaucerGateRunner.StopAfterCurrent, on => GoldSaucerGateRunner.StopAfterCurrent = on,
                GamesStrings.StopAfterCurrentTaskHelp) : null,
            running ? GoldSaucerGateRunner.Status : null,
            Schedule, Enumerable.Range(0, entries.Count).Select(Row).ToArray(), i => FillerSettings(entries[i]), Change, Add));
    }

    private static FillerEdit FillerSettings(BetweenGatesEntry entry)
    {
        Pick? opponent = null;
        Flag? all = null;
        Count? rank = null;
        if (entry.Game == BetweenGatesActivity.TripleTriad)
        {
            var choices = BetweenGatesList.GetTriadNpcs().ToArray();
            var names = choices.Select(n => GetTriadNpcName(n) ?? n.triadId.ToString()).ToArray();
            opponent = new(GetTriadNpcName(BetweenGatesList.FindTriadNpc(entry)) ?? GamesStrings.ChooseAnOpponent, names,
                i => { entry.TriadId = choices[i].triadId; C.Save(); });
            all = Setting(entry.UntilAllCards, on => entry.UntilAllCards = on);
        }
        else if (entry.Game == BetweenGatesActivity.ChocoboRacing)
            rank = Limit(entry.RankGoal, 0, ChocoboBreeding.ChocoboBreedingPlan.MaxRank, n => entry.RankGoal = n);
        return new(Limit(entry.Goal, 0, 9999, n => entry.Goal = n), rank, opponent, all, FillerHelp(entry));
    }

    private static string? FillerHelp(BetweenGatesEntry entry) => entry.Game switch
    {
        BetweenGatesActivity.ChocoboRacing => GamesStrings.ChocoboRacingBetweenGATEsHelp,
        BetweenGatesActivity.ChocoboBreeding => GamesStrings.ChocoboBreedingBetweenGATEsHelp,
        BetweenGatesActivity.Mahjong => GamesStrings.DomanMahjongBetweenGATEsHelp,
        BetweenGatesActivity.MiniCactpot => GamesStrings.MiniCactpotBetweenGATEsHelp,
        BetweenGatesActivity.JumboCactpot => GamesStrings.JumboCactpotBetweenGATEsHelp,
        _ => null
    };

    private static string? GetTriadNpcName(GameNpcInfo? npc) =>
        npc == null ? null : TriadNpcDB.Get().FindByID(npc.npcId)?.Name;
}
