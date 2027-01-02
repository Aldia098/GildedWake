using Saucy.ChocoboBreeding;
using Saucy.ChocoboRacing;
using System;
using System.Collections.Generic;
using System.Linq;
using static Saucy.ChocoboBreeding.GoalRun;

namespace Saucy;

public unsafe partial class PluginUI
{
    private static string StarPercent(double value) =>
        value is > 0.99995 and < 1 ? ">99.99%" : value.ToString("0.##%");

    private static ParentInfo GuideParent(BreedingForm parent)
    {
        var dye = RaceChocobo.FeatherColours.FirstOrDefault(c => c.RowId == parent.Colour);
        string side = parent.Female ? "母鸟" : "父鸟";
        return new($"{side}　G{parent.Pedigree} · {BagLabel(parent)}", ColourLabel(parent.Colour),
            dye.RowId > 0 ? dye.Color & 0xffffffu : null, () => $"{StockLabel(parent)}\n{StockGenes(parent)}".TrimEnd());
    }

    private static Forecast? ReadOdds(BreedingStep? step, int covers, IReadOnlyList<BreedingForm> forms, GoalPlanner.Goal goal) =>
        DescribeOdds(StarOdds.ForDisplay(step, forms, StarTracker.History, goal), covers, goal);

    private static Forecast? DescribeOdds(StarOdds.Forecast? forecast, int covers, GoalPlanner.Goal goal, int count = 0)
    {
        if (ChocoboRacingSession.IsEnabled || ChocoboRacingSession.IsInRace || forecast is not { } odds) return null;
        string hint = ForecastHelp(odds, covers, goal);
        if (odds.NextPair is not { } pair) return new(null, StarPercent(odds.Chance), hint);
        if (count > 0)
            hint = $"{Text("Best")} · {Text("PairCount")} {count} {Text("Pairs")} → G{pair.Grade}\n{hint}";
        return new(new(GuideParent(pair.Father), GuideParent(pair.Mother), StarPercent(pair.Registered),
            goal.Colour == 0 ? "不限" : StarPercent(pair.Colour), StarPercent(pair.Success), hint,
            goal.Ability == 0 ? null : StarPercent(pair.Ability)), null, null);
    }

    private static string ForecastHelp(StarOdds.Forecast forecast, int covers, GoalPlanner.Goal goal)
    {
        var detail = Text("StarHelp");
        if (forecast.NextPair is { } pair)
        {
            if (goal.Ability != 0)
                detail += $"\n先天技能　{RaceChocobo.AbilityName(goal.Ability)}　{StarPercent(pair.Ability)}（按双亲等概率传承估算）";
            if (goal.Colour != 0)
            {
                detail += $"\n{Text("Colour")} {StarPercent(pair.Colour)}";
                if (goal.RequirePerfect && pair.Grade == 9)
                    detail += $"    ·    {Text("Chance")} {StarPercent(pair.Success)}";
            }
            var tries = Math.Min(covers, pair.Uses);
            if (tries > 1)
                detail += goal.Ability != 0
                    ? $"\n本组 {tries} 胎至少一次达标　{StarPercent(pair.Any(tries))}"
                    : $"\n{Text("StarGroup")} ×{tries}   ·   {Text("StarAny")} {StarPercent(StarOdds.Cumulative(pair.Registered, tries))}";
        }
        return detail;
    }
}
