// SPDX-License-Identifier: AGPL-3.0-or-later
using System;

namespace Saucy;

public unsafe partial class PluginUI
{
    private static void CheckRibbonMeters(Action<bool, string> check)
    {
        const long start = 1_800_000_000;
        check(RibbonMeter.Timeline(start + 135, start, start + 270, 1200, "剩余", "") is { Value: .5f, Label:"剩余 2:15" } &&
            RibbonMeter.Timeline(start + 75, start, start + 75, 1200, "剩余", "") is { Value:1 } &&
            RibbonMeter.Timeline(start - 1, start, start + 270, 1200, "", "") == null &&
            RibbonMeter.Timeline(start + 76, start, start + 75, 1200, "", "") == null &&
            RibbonMeter.Timeline(start, start, start, 1200, "", "") == null &&
            RibbonMeter.Timeline(start, 0, start + 270, 1200, "", "") == null, "live GATE timestamps and stale readings");
        check(RibbonMeter.Duty(start, 0, 0, 90, 180) is { Value:.5f, Label:"剩余 1:30" } &&
            RibbonMeter.Duty(start + 60, start, start + 180, 45, 180)?.Value == .75f &&
            RibbonMeter.Duty(start + 90, start, start + 180, 0, 180)?.Value == .5f &&
            RibbonMeter.Duty(start - 1, start, start + 180, 5, 180) == null &&
            RibbonMeter.Duty(start, 0, 0, 45, 40) == null &&
            RibbonMeter.Duty(start, 0, 0, 5, 7200) == null, "duty clock, countdown-only director and pre-start");
        check(RibbonMeter.Countdown(900, 1800, "领鸟", "") is { Value:.5f,Label:"领鸟 15:00" } &&
            RibbonMeter.Countdown(4.1, 30, "剩余", "") is { Label:"剩余 0:05" } &&
            RibbonMeter.Countdown(double.NaN, 30, "", "") == null &&
            RibbonMeter.Countdown(31, 30, "", "") == null && RibbonMeter.Countdown(0,0,"","") == null,
            "receipt clock, subsecond rounding and unavailable durations");
        check(RibbonMeter.Ticket(0,3,1) is { Value: >0 and <.1f } && RibbonMeter.Ticket(0,3,5)?.Value == RibbonMeter.Ticket(1,3,0)?.Value &&
            RibbonMeter.Ticket(0,1,5)?.Value == 1 && RibbonMeter.Count(1,3,"张","",.5f)?.Value == .5f &&
            RibbonMeter.Count(0,0,"","") == null && RibbonMeter.Count(-1,1,"","") == null,
            "partial first game, batch boundaries and zero totals");
        foreach (var item in new[] {NavItem.OutOnALimb,NavItem.FinerMiner,NavItem.CuffACur,NavItem.CrystalTowerStriker,
            NavItem.MonsterToss,NavItem.MooglesPaw,NavItem.GateRunner,NavItem.SliceIsRight,NavItem.AnyWayTheWindBlows,
            NavItem.AirForceOne,NavItem.LeapOfFaith,NavItem.Cliffhanger,NavItem.ChocoboBreeding,NavItem.KeyboundBrawler,
            NavItem.Mahjong,NavItem.MiniCactpot,NavItem.JumboCactpot,NavItem.TripleTriad,NavItem.Deck,NavItem.CardTour,
            NavItem.OpenTournament,NavItem.BattlehallCup})
        {
            var live = new RibbonStatus(item, "", "");
            var begin = RibbonLight.For(live, 0, false);
            var moved = RibbonLight.For(live, 1200, false);
            check(begin.Pending && begin.Length > 0 && moved.Start > begin.Start && moved.Start + moved.Length <= 1 &&
                RibbonLight.For(live with { Progress = 0 }, 0, false) == begin &&
                RibbonLight.For(live, 500, true) == RibbonLight.For(live, 900, true), "running light, first round and calm " + item);
            var partial = RibbonLight.For(live with { Progress=.385f }, 1700, false);
            check(!partial.Pending && partial.Start + partial.Length <= .386f && RibbonLight.For(live with { Progress=1 }, 0, false) == default &&
                RibbonLight.For(live with { Held=true }, 0, false)==default, "progress light bounded to completed work " + item);
        }
        check(RibbonLight.For(new(NavItem.Home,"",""),500,false)==default &&
            RibbonLight.For(new(NavItem.ChocoboRacing,"","",.5f),500,false)==default, "preserve idle and actual race progress");
    }
}
