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
    private static readonly RetirementReview lessons = new();
    private static bool confirmReset;
    private static long previewAt;
    private static ulong previewOwner;
    private static BreedingForm? previewAdult;
    private static byte previewLearned;
    private static GoalPlanner.Decision? nextBird;
    private static int compared;

    private static string ColourLabel(byte id) =>
        RaceChocobo.FeatherColours.FirstOrDefault(c => c.RowId == id) is { RowId: > 0 } dye
            ? RaceChocobo.FeatherName(dye) : Text("UnknownColour");

    private static string BagLabel(BreedingForm f) => f.SlotKey == uint.MaxValue ? Text("Racer") :
        $"{Text("Bag")} {(f.SlotKey >> 16) + 1}-{(f.SlotKey & 65535) + 1:D2}";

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

    private static void ResetGoalPreview(bool affectsLessons = true)
    {
        previewAt = 0;
        retirement.Reset();
        if (affectsLessons) lessons.Reset();
        confirmReset = false;
        SetNotice("");
    }

    private static void RestoreSelection(SelectionProgress saved)
    {
        raisingMode = RaisingMode.Breed;
        RaceCfg.GoalColour = saved.Colour;
        RaceCfg.GoalRequirePerfect = saved.Perfect;
        RaceCfg.GoalAbility = saved.Inherited;
        RaceCfg.GoalLearned = saved.Learned;
        RaceCfg.GoalCoverLimit = Math.Clamp(saved.CoverLimit, 1, MaxCovers);
        RaceCfg.GoalBuyLimit = Math.Clamp(saved.BuyLimit, 0, MaxPurchases);
        ResetGoalPreview();
    }

    private static void CheckGoalOwner(GoalPlanner.Adult? own)
    {
        if (previewOwner != Svc.PlayerState.ContentId || (own == null) != (previewAdult == null) ||
            own != null && (!GoalPlanner.Same(own.Stock, previewAdult!) || previewLearned != own.Learned))
        {
            if (previewOwner != Svc.PlayerState.ContentId)
            {
                ResetGoalPreview();
                if (SavedPlan is { } saved) RestoreSelection(saved);
                else if (previewOwner != 0) raisingMode = RaisingMode.OnlyRace;
            }
            previewOwner = Svc.PlayerState.ContentId;
            previewAdult = own?.Stock;
            previewLearned = own?.Learned ?? 0;
            lessons.Reset();
            retirement.Reset();
            previewAt = 0;
        }
    }

    // The estimate includes both breeding inventory and the space for replacement forms.
    private static GoalPlanner.Decision EvaluateGoal(GoalPlanner.Adult? own, GoalPlanner.Goal goal, bool keepRacer,
        IReadOnlyList<BreedingForm> forms, int covers, int buys, SkillQuote quote, out string? blocker)
    {
        if (keepRacer || nextBird == null || Environment.TickCount64 >= previewAt)
        {
            previewAt = Environment.TickCount64 + 800;
            // Preview the same plan as the runner. The approval below is deliberately
            // separate, so the owner can inspect the match and costs before consenting.
            var board = GoalPlanner.Assess(keepRacer ? [] : forms, goal);
            nextBird = GoalPlanner.Next(own, forms, board, goal, DateTime.Now, covers, buys, true,
                keepRacer ? NextTraining(ConfiguredStats) : null, allowParentLesson: quote.Parent.Skill != 0,
                canCover: RaceChocobo.CanCover);
            compared = board.Pairs.Count + (own == null || keepRacer ? 0 :
                forms.Count(m => GoalPlanner.Evaluate(own.Certificate(goal), m, goal) != null));
        }
        blocker = Blocker(goal, own) ?? quote.Issue;
        if (blocker == null && nextBird.Step is { Lesson: not null } lesson &&
            StableErrand.TryGetCost(lesson, out int cost) && cost > 0 && !StableErrand.CanAfford(lesson, cost))
            blocker = Text("Funds");
        if (blocker == null && nextBird.Step is { } planned &&
            GoalPlanner.SlotsNeeded(planned, nextBird.AfterRetirement, own != null) is > 0 and var slots &&
            !RaceChocobo.HasSpace(slots))
            blocker = $"{Text("Full")}  (≥ {slots})";
        return nextBird;
    }

    private static void ResetAfterStart()
    {
        retirement.Reset();
        lessons.Reset();
        confirmReset = false;
        previewAt = 0;
    }

    private static StablePrice[] GoalCosts(GoalPlanner.Decision choice, GoalPlanner.Goal goal, int covers, int buys,
        StablePrice[]? plannedItems = null)
    {
        var price = buys == 0 ? 0 : PermitPrice();
        if (buys > 0 && price <= 0) return [new(Text("Price"))];
        var cost = GoalEstimate.Calculate(choice, goal, covers, buys, price, RaceChocobo.FeeAt);
        var step = choice.AfterRetirement ?? choice.Step;
        if (plannedItems != null)
        {
            // The reference already includes the first permit. A spending limit
            // or a payment made on an earlier run is never part of the subtotal.
            var reference = GoalEstimate.PromotionReference(step, covers, buys, price, RaceChocobo.FeeAt(9));
            int? gil = reference?.Gil ?? (cost.Gil > 0 ? cost.Gil : (int?)null);
            return [BreedingBill(gil, reference?.Mgp ?? cost.Mgp, cost.MaxGil, cost.MaxMgp, plannedItems)];
        }
        var lines = new List<StablePrice>();
        if (step?.Kind == BreedingStepKind.Cover)
        {
            bool promotion = cost.Mgp > 0;
            string label = !promotion ? "预计配种费" : cost.Mgp == (9 - step.Number) * price ? Text("PlanCost") : Text("Estimate");
            lines.Add(new(label, cost.Gil, promotion ? cost.Mgp : null,
                promotion ? "含后续补证估算，不含传送费" : "按这对亲鸟估算，不含传送费"));
        }
        else if (step?.Kind == BreedingStepKind.BuyPermission)
        {
            lines.Add(new(Text("NextCost"), Mgp: cost.Mgp, Note: Text("Recalc")));
            if (GoalEstimate.PromotionReference(step, covers, buys, price, RaceChocobo.FeeAt(9)) is { } reference)
                lines.Add(new(Text("PlanCost"), reference.Gil, reference.Mgp));
        }
        else lines.Add(new(Text("PendingCost")));
        return [.. lines];
    }

    private static Flag? ReviewRetirement(GoalPlanner.Adult? own, BreedingStep? step, StablePrice[] costs, bool available)
    {
        if (!available || own == null) { retirement.Reset(); return null; }
        string Identity(BreedingForm? f) => f == null ? "" : $"{f.Identity}-{f.SlotKey}-{f.ItemId}-{f.Capacity}-{f.Colour}-{f.Ability}";
        var key = $"{previewOwner}/{raisingMode}/{Identity(own.Stock)}/{own.ActualMask}/{step?.Kind}/" +
            $"{Identity(step?.Selected)}/{Identity(step?.Partner)}/{RaceCfg.GoalColour}/{RaceCfg.GoalRequirePerfect}/" +
            $"{SelectionGoal(raisingMode).Ability}/{SelectionGoal(raisingMode).Learned}/{own.Learned}/" +
            $"{RaceCfg.GoalCoverLimit}/{RaceCfg.GoalBuyLimit}/{string.Join<StablePrice>("/", costs)}";
        return retirement.Bind(key);
    }

    private static Estimate ReviewGoal(GoalPlanner.Adult? own, IReadOnlyList<BreedingForm> forms, GoalPlanner.Goal goal,
        GoalPlanner.Decision choice, int covers, int buys, string? blocker, SkillQuote quote, bool confirmed, bool resume,
        StablePrice[] plannedItems)
    {
        var step = choice.Step;
        var next = choice.AfterRetirement ?? step;
        var forecast = DescribeOdds(StarOdds.ForPlan(choice, own, forms, StarTracker.History, goal), covers,
            choice.Promoting ? GoalPlanner.RaisePedigree : goal, compared);
        bool stalePair = next?.Kind == BreedingStepKind.Cover && forecast?.Pair == null;
        if (stalePair) blocker ??= "配对信息已变化，正在重新核对证书。";
        var advice = new List<string>();
        if (step == null) blocker ??= Text(choice.Reason.ToString());
        else if (blocker == null)
        {
            if (next is { Kind: BreedingStepKind.Register, Selected: { } young })
                advice.Add(Text("Pick") + "　" + StockLabel(young));
            // The pair cards describe the reserved match. Keep any intervening
            // race and irreversible retirement explicit before accepting consent.
            if (step.Kind != BreedingStepKind.Cover)
            {
                string reason = step.Kind is BreedingStepKind.Wait or BreedingStepKind.Collect or BreedingStepKind.Race or BreedingStepKind.Retire
                    ? RaceChocobo.Describe(step) : Text(choice.Reason.ToString());
                advice.Add(Text("First") + "　" + reason);
            }
        }
        StablePrice[] prices = step == null || stalePair ? [] : GoalCosts(choice, goal, covers, buys, plannedItems);
        bool available = blocker == null && step != null;
        if (available && !confirmed) advice.Add(LessonReminder);
        var approve = ReviewRetirement(own, next, prices, available);
        bool enabled = available && confirmed && (own == null || approve is { On: true });
        void Start()
        {
            if (!enabled || previewAt == 0 || goal != SelectionGoal(raisingMode) || (own != null && !retirement.Approved)) return;
            if (quote.Required && !lessons.Approved) return;
            Begin(goal, own, retirement.Approved, reviewed: quote);
            ResetAfterStart();
        }
        return new(forecast, [.. advice], prices, blocker, available ? Text("Consent") : null, approve,
            new("StartGoal", resume ? "继续配种与巡回" : "开始配种与巡回", enabled ? Start : null, true,
                Hint: Text("BudgetHint") + "\n" + Text("Later")), SingleStep(goal.SkillFilter || choice.Promoting));
    }

    private static Estimate ReviewPedigree(GoalPlanner.Adult? own, IReadOnlyList<BreedingForm> forms, BreedingStep? step)
    {
        string? warning = !RaceChocobo.AreBagsLoaded ? Text("Unknown") : !MappingTheRealm.Available ? Text("Nav") :
            !RaceChocobo.CanCover ? "首次配种将引导完成「将希望托付于未来」，按训练属性领取饲料。" : null;
        StablePrice[] costs = [];
        if (RaceChocobo.AreBagsLoaded)
        {
            var (mgp, gil, manuals) = BreedingRun.EstimateCosts();
            costs = [new("预计费用", gil, mgp, "不含传送费"), new("技能教本上限", Mgp: manuals)];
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
            new("StartGoal", Text("Start"), enabled ? Start : null, true, Hint: GamesStrings.BreedToPedigree9AutomaticallyHelp), SingleStep(false));
    }
}
