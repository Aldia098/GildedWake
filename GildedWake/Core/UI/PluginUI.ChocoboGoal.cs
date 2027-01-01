using Saucy.ChocoboBreeding;
using Saucy.IPC;
using Saucy.Resources.Games;
using System;
using System.Collections.Generic;
using System.Linq;
using static Saucy.ChocoboBreeding.GoalRun;

namespace Saucy;

public unsafe partial class PluginUI
{
    private static RaisingMode raisingMode;
    private static readonly RetirementReview retirement = new();
    private static long previewAt;
    private static ulong previewOwner;
    private static BreedingForm? previewAdult;
    private static GoalPlanner.Decision? nextBird;
    private static int compared;

    private static string ColourLabel(byte id) =>
        RaceChocobo.FeatherColours.FirstOrDefault(c => c.RowId == id) is { RowId: > 0 } dye
            ? RaceChocobo.FeatherName(dye) : Text("UnknownColour");

    private static string BagLabel(BreedingForm f) => f.SlotKey == uint.MaxValue ? Text("Racer") :
        $"{Text("Bag")} {(f.SlotKey >> 16) + 1}-{(f.SlotKey & 65535) + 1:D2}";

    private static string Money(int mgp, int gil) => $"{mgp:N0} MGP   ·   {gil:N0} {Text("Gil")}";

    private static string StockLabel(BreedingForm f)
    {
        var type = f.SlotKey == uint.MaxValue || f.Kind == FormKind.Fledgling ? "" :
            $"  {Text(f.Kind == FormKind.Permission ? "Permission" : "Retired")} ×{f.Capacity}";
        return $"{(f.Female ? "♀" : "♂")}  {ColourLabel(f.Colour)}   G{f.Pedigree}   {BagLabel(f)}{type}";
    }

    private static string StockGenes(BreedingForm f) =>
        f.SireStars is not { Length: >= 5 } || f.DamStars is not { Length: >= 5 } ? "" :
        RaceChocobo.AbilityName(f.Ability) + "\n" + string.Join("\n", Enumerable.Range(0, 5)
            .Select(i => $"{StatName(i)}   ♂ {StarText(f.SireStars[i])}   ♀ {StarText(f.DamStars[i])}"));

    private static void ResetGoalPreview()
    {
        previewAt = 0;
        retirement.Reset();
        SetNotice("");
    }

    private static void CheckGoalOwner(GoalPlanner.Adult? own)
    {
        if (previewOwner != Svc.PlayerState.ContentId || (own == null) != (previewAdult == null) ||
            own != null && !GoalPlanner.Same(own.Stock, previewAdult!))
        {
            if (previewOwner != Svc.PlayerState.ContentId) SetNotice("");
            previewOwner = Svc.PlayerState.ContentId;
            previewAdult = own?.Stock;
            retirement.Reset();
            previewAt = 0;
        }
    }

    // The estimate includes both breeding inventory and the space for replacement forms.
    private static GoalPlanner.Decision EvaluateGoal(GoalPlanner.Adult? own, GoalPlanner.Goal goal, bool keepRacer,
        IReadOnlyList<BreedingForm> forms, int covers, int buys, out string? blocker)
    {
        if (keepRacer || nextBird == null || Environment.TickCount64 >= previewAt)
        {
            previewAt = Environment.TickCount64 + 800;
            // Preview the same plan as the runner. The approval below is deliberately
            // separate, so the owner can inspect the match and costs before consenting.
            var board = GoalPlanner.Assess(keepRacer ? [] : forms, goal);
            nextBird = GoalPlanner.Next(own, forms, board, goal, DateTime.Now, covers, buys, true,
                keepRacer ? NextTraining(ConfiguredStats) : null);
            compared = board.Pairs.Count + (own == null || keepRacer ? 0 :
                forms.Count(m => GoalPlanner.Evaluate(own.Stock, m, goal) != null));
        }
        blocker = Blocker(goal, own);
        if (blocker == null && nextBird.Step is { } planned &&
            GoalPlanner.SlotsNeeded(planned, nextBird.AfterRetirement, own != null) is > 0 and var slots &&
            !RaceChocobo.HasSpace(slots))
            blocker = $"{Text("Full")}  (≥ {slots})";
        return nextBird;
    }

    private static void ResetAfterStart()
    {
        retirement.Reset();
        previewAt = 0;
    }

    private static string[] GoalCosts(GoalPlanner.Decision choice, GoalPlanner.Goal goal, int covers, int buys, bool running = false)
    {
        var price = buys == 0 ? 0 : PermitPrice();
        if (buys > 0 && price <= 0) return [Text("Price")];
        var cost = GoalEstimate.Calculate(choice, goal, covers, buys, price, RaceChocobo.FeeAt);
        var step = choice.AfterRetirement ?? choice.Step;
        var lines = new List<string>();
        if (step?.Kind == BreedingStepKind.Cover)
        {
            bool projected = step.Number < 9 && price > 0 && cost.Mgp == (9 - step.Number) * price;
            var label = projected ? "PlanCost" : step.Number < 9 ? "Estimate" : cost.Partial ? "GroupEstimate" : "Estimate";
            lines.Add($"{Text(label)}　{Money(cost.Mgp, cost.Gil)}");
        }
        else if (step?.Kind == BreedingStepKind.BuyPermission)
        {
            lines.Add($"{Text("NextCost")}　{Money(cost.Mgp, cost.Gil)} · {Text("Recalc")}");
            if (GoalEstimate.PromotionReference(step, covers, buys, price, RaceChocobo.FeeAt(9)) is { } reference)
                lines.Add($"{Text("PlanCost")}　{Money(reference.Mgp, reference.Gil)}");
        }
        else lines.Add(Text("PendingCost"));
        if (!running) lines.Add($"{Text(RaceCfg.AutoTrain == true ? "BreedCap" : "Cap")}　{Money(cost.MaxMgp, cost.MaxGil)} · {Text("Travel")}");
        return [.. lines];
    }

    private static Flag? ReviewRetirement(GoalPlanner.Adult? own, BreedingStep? step, string[] costs, bool available)
    {
        if (!available || own == null) { retirement.Reset(); return null; }
        string Identity(BreedingForm? f) => f == null ? "" : $"{f.Identity}-{f.SlotKey}-{f.ItemId}-{f.Capacity}-{f.Colour}";
        var key = $"{previewOwner}/{raisingMode}/{Identity(own.Stock)}/{own.ActualMask}/{step?.Kind}/" +
            $"{Identity(step?.Selected)}/{Identity(step?.Partner)}/{RaceCfg.GoalColour}/{RaceCfg.GoalRequirePerfect}/" +
            $"{RaceCfg.GoalCoverLimit}/{RaceCfg.GoalBuyLimit}/{string.Join("/", costs)}";
        return retirement.Bind(key);
    }

    private static Estimate ReviewGoal(GoalPlanner.Adult? own, IReadOnlyList<BreedingForm> forms, GoalPlanner.Goal goal,
        GoalPlanner.Decision choice, int covers, int buys, string? blocker)
    {
        var step = choice.Step;
        var next = choice.AfterRetirement ?? step;
        var forecast = blocker == null || step?.Kind != BreedingStepKind.Cover ? ReadOdds(step, covers, forms, goal) : null;
        var advice = new List<string>();
        if (step == null) blocker ??= Text(choice.Reason.ToString());
        else if (blocker == null)
        {
            if (next is { Kind: BreedingStepKind.Cover, Selected: { } a, Partner: { } b } &&
                GoalPlanner.Evaluate(a, b, goal) is { } pair)
            {
                advice.Add($"{Text("Best")} · {Text("PairCount")} {compared} {Text("Pairs")} → G{pair.Grade}");
                if (forecast?.Pair == null)
                {
                    advice.Add(StockLabel(pair.Father)); advice.Add(StockLabel(pair.Mother));
                }
            }
            else if (next is { Kind: BreedingStepKind.Register, Selected: { } young })
                advice.Add(Text("Pick") + "　" + StockLabel(young));
            string reason = step.Kind is BreedingStepKind.Wait or BreedingStepKind.Collect or BreedingStepKind.Race or BreedingStepKind.Retire
                ? RaceChocobo.Describe(step) : Text(choice.Reason.ToString());
            advice.Add(Text("First") + "　" + reason);
        }
        string[] prices = step == null ? [] : GoalCosts(choice, goal, covers, buys);
        bool available = blocker == null && step != null;
        var approve = ReviewRetirement(own, next, prices, available);
        bool enabled = available && (own == null || approve is { On: true });
        void Start()
        {
            if (!enabled || previewAt == 0 || goal != Configured(false) || (own != null && !retirement.Approved)) return;
            Begin(goal, own, retirement.Approved);
            ResetAfterStart();
        }
        return new(forecast, [.. advice], prices, blocker, available ? Text("Consent") : null, approve,
            new("StartGoal", "开始配种与巡回", enabled ? Start : null, true, Hint: Text("BudgetHint") + "\n" + Text("Later")), SingleStep());
    }

    private static Estimate ReviewPedigree(GoalPlanner.Adult? own, IReadOnlyList<BreedingForm> forms, BreedingStep? step)
    {
        string? warning = !RaceChocobo.AreBagsLoaded ? Text("Unknown") : !MappingTheRealm.Available ? Text("Nav") :
            !RaceChocobo.CanCover ? RaceChocobo.UnlockCoveringText : null;
        string[] costs = [];
        if (RaceChocobo.AreBagsLoaded)
        {
            var (mgp, gil, manuals) = BreedingRun.EstimateCosts();
            costs = [Loc.Format(GamesStrings.BreedingRunCostsXMGPYGilZForManuals, mgp.ToString("N0"), gil.ToString("N0"), manuals.ToString("N0"))];
        }
        bool ready = BreedingRun.CanStart && RaceChocobo.AreBagsLoaded;
        var approval = ReviewRetirement(own, step, costs, ready);
        bool enabled = ready && (own == null || approval is { On: true });
        void Start()
        {
            if (!enabled || own != null && !retirement.Approved || !BreedingRun.CanStart) return;
            var racer = RaceChocobo.ReadAdult();
            if ((own == null) != (racer == null) || own != null && !GoalPlanner.Same(own.Stock, racer!.Stock)) return;
            BreedingRun.Start();
            ResetAfterStart();
        }
        return new(ReadOdds(step, 1, forms, new(0)), step == null ? [] : [GamesStrings.NextStep + "　" + RaceChocobo.Describe(step)],
            costs, warning, Text("ProgressWarning"), approval,
            new("StartGoal", Text("Start"), enabled ? Start : null, true, Hint: GamesStrings.BreedToPedigree9AutomaticallyHelp), SingleStep());
    }
}
