using Saucy.ChocoboRacing;
using Saucy.IPC;
using Saucy.Resources.Games;
using System;
using System.Linq;

namespace Saucy.ChocoboBreeding;

// Only the target and usage counters survive logout. Consent is per session.
internal static partial class GoalRun
{
    private static ulong owner;
    private static GoalPlanner.Goal goal;
    private static bool canRetire;
    private static int youngBefore;
    private static int retiredBefore;
    private static int matchingRetiredBefore;
    private static int matchingBoughtBefore;
    private static int permissionsBefore;
    private static BreedingForm? expectedRacer;
    private static BreedingForm? expectedCertificate;
    private static BreedingStep? afterRetirement;
    internal static bool Active => owner != 0;
    public static bool SamePlayer => Active && Svc.PlayerState.ContentId == owner;
    public static int CoversLeft { get; private set; }
    public static int CoverLimit { get; private set; }
    public static int PurchasesLeft { get; private set; }
    public static string Notice { get; private set; } = "";
    internal static void SetNotice(string message) => Notice = message;
    public static GoalPlanner.Goal Target => goal;
    public static GoalPlanner.Decision? Current { get; private set; }
    public static int SpentMgp { get; private set; }
    public static int SpentGil { get; private set; }
    private static int pendingCost;
    private static int priceCap;
    private static int feedPriceCap;
    private static int feedLimit;
    public static bool Leveling { get; private set; }
    public static int[] TrainingStats { get; private set; } = [];
    public static int SessionsDone { get; private set; }
    public static int PlannedSessions => feedLimit;
    public static int FeedSpent { get; private set; }
    public static int FeedBudget => feedPriceCap * feedLimit;
    public static int[] ConfiguredStats => GoalTraining.Stats(C.ChocoboRacing.AutoTrain == true, RaceChocobo.TrainedStats);
    public static bool TrainingOnly { get; private set; }

    public static int TrainingLimit(GoalPlanner.Adult? own, int[] stats) =>
        stats.Length == 0 ? 0 : own == null ? ChocoboBreedingPlan.MaxRank :
            GoalTraining.Limit(own.Rank, RaceChocobo.Sessions, RaceChocobo.StatPercents, stats);

    public static GoalTraining? NextTraining(int[] stats) =>
        stats.Length == 0 || !RaceChocobo.IsLoaded ? null :
            GoalTraining.Next(RaceChocobo.StatPercents, stats, RaceChocobo.Sessions);

    public const int MaxCovers = 40;
    public const int MaxPurchases = 40;

    public static GoalPlanner.Goal Configured(bool levelOnly)
    {
        if (levelOnly) return new(0, LevelOnly: true);
        var cfg = C.ChocoboRacing;
        return new(cfg.GoalColour, cfg.GoalAbility, cfg.GoalRequirePerfect, Learned: cfg.GoalLearned, Selection: true,
            LearnedFamily: RaceChocobo.Family(cfg.GoalLearned), InheritedFamily: RaceChocobo.Family(cfg.GoalAbility));
    }

    public static bool KeepsRacer(GoalPlanner.Goal target, GoalPlanner.Adult? own) =>
        target.LevelOnly || own != null && GoalPlanner.Achieved(own, target);

    public static int PermitPrice() =>
        StableErrand.TryPermissionPrice(9, false, out var male) && StableErrand.TryPermissionPrice(9, true, out var female)
            ? Math.Max(male, female) : 0;

    public static string? Blocker(GoalPlanner.Goal target, GoalPlanner.Adult? own)
    {
        if (!RaceChocobo.IsLoaded || BreedingRun.IsRunning || StableErrand.IsRunning || PermissionDiscard.IsRunning ||
            ChocoboRacingSession.IsEnabled || GoldSaucerGateRunner.IsRunning || GoldSaucerGameActivity.IsAnyGamePlaying() ||
            Svc.PlayerState.ContentId == 0 || !StableErrand.CanStart) return Text("Paused");
        if (target.Colour != 0 && !RaceChocobo.FeatherColours.Any(c => c.RowId == target.Colour)) return Text("Invalid");
        if (target.Ability != 0 && !RaceChocobo.Abilities.ContainsKey(target.Ability)) return "先天技能不可用，请重新选择。";
        if (target.Learned != 0 && !RaceChocobo.Abilities.ContainsKey(target.Learned)) return "后天技能不可用，请重新选择。";
        if (target.Conflicting) return "先天与后天不能选同一类技能，请更换其中一项。";
        if (target.Selection && (!RaceChocobo.AreBagsLoaded || own != null && own.Learned != RaceChocobo.LearnedAbility))
            return Text("Unknown");
        if (KeepsRacer(target, own) && own == null) return Text("NoRacer");
        var stats = ConfiguredStats;
        var unitCap = StableErrand.FeedPriceLimit(stats);
        if (stats.Length > 0 && unitCap <= 0) return Text("Price");
        if (KeepsRacer(target, own))
        {
            if (NextTraining(stats) is not { Sessions: > 0 } order) return null;
            var issue = TrainingIssue(new(BreedingStepKind.Train, Number: 1, Training: order), unitCap, unitCap);
            return issue == null ? null : Text(issue);
        }
        if (!RaceChocobo.AreBagsLoaded) return Text("Unknown");
        if (!target.Selection && !RaceChocobo.CanCover) return RaceChocobo.UnlockCoveringText;
        if (!MappingTheRealm.Available) return Text("Nav");
        if (C.ChocoboRacing.GoalBuyLimit > 0 && PermitPrice() == 0) return Text("Price");
        return null;
    }

    public static string Text(string key) => key switch
    {
        nameof(GoalPlanner.Reason.NoAbility) => "现有亲鸟无法传承目标技能，请补充合适的证书。",
        nameof(GoalPlanner.Reason.PrepareParent) => "亲鸟学习目标技能后退役，选择该技能传承。",
        nameof(GoalPlanner.Reason.TeachFinal) => "保留已达标的赛鸟，学习指定后天技能。",
        nameof(GoalPlanner.Reason.Experience) => "先学习经验值提高 III，练到 40 级后退役配种。",
        nameof(GoalPlanner.Reason.Unlock) => "先完成「将希望托付于未来」，解锁配种。",
        "LessonLimit" => "教材或遗忘水用量超出确认范围，已暂停。请核对背包。",
        _ => GamesStrings.ResourceManager.GetString("Goal" + key, GamesStrings.Culture) ?? key
    };

    public static void Begin(GoalPlanner.Goal target, GoalPlanner.Adult? shown, bool allowCurrent,
        bool trainingOnly = false, SkillQuote reviewed = default)
    {
        var own = RaceChocobo.ReadAdult();
        if (Blocker(target, own) != null || (own == null) != (shown == null) ||
            own != null && (!GoalPlanner.Same(own.Stock, shown!.Stock) || own.ActualMask != shown.ActualMask ||
                target.Selection && own.Learned != shown.Learned)) return;
        if (target.Selection && !trainingOnly)
        {
            RaceChocobo.RefreshForms();
            if (target != Configured(false) || reviewed.Issue != null ||
                reviewed != QuoteSkills(target, own, RaceChocobo.GetForms()))
            {
                SetNotice("背包或技能费用有变化，请重新核对。");
                return;
            }
        }
        var keepRacer = KeepsRacer(target, own);
        if (!keepRacer && own != null && !allowCurrent) return;
        if (trainingOnly && (!keepRacer || NextTraining(ConfiguredStats) is not { Sessions: > 0 })) return;
        Initialize(target, own, allowCurrent, trainingOnly, ConfiguredStats, reviewed);
        BreedingRun.StartGoal();
    }

    // A direct pedigree run has just registered its G9. Continue with the same
    // protected leveling process as a colour match or an existing racer.
    internal static void RaiseRegisteredBird(GoalPlanner.Adult own, int[] stats) =>
        Initialize(new(0, LevelOnly: true), own, false, false, stats);

    private static void Initialize(GoalPlanner.Goal target, GoalPlanner.Adult? own,
        bool allowCurrent, bool trainingOnly, int[] stats, SkillQuote reviewed = default)
    {
        var cfg = C.ChocoboRacing;
        var keepRacer = KeepsRacer(target, own);
        owner = Svc.PlayerState.ContentId;
        goal = target;
        Leveling = keepRacer;
        TrainingOnly = trainingOnly;
        TrainingStats = stats;
        feedPriceCap = StableErrand.FeedPriceLimit(TrainingStats);
        feedLimit = TrainingLimit(keepRacer ? own : null, TrainingStats);
        if (trainingOnly) feedLimit = Math.Min(feedLimit, RaceChocobo.Sessions);
        SessionsDone = FeedSpent = 0;
        canRetire = !keepRacer && (own == null || allowCurrent);
        expectedRacer = own?.Stock;
        expectedCertificate = null;
        afterRetirement = null;
        Current = null;
        CoverLimit = CoversLeft = keepRacer ? 0 : Math.Clamp(cfg.GoalCoverLimit, 1, MaxCovers);
        PurchasesLeft = keepRacer ? 0 : Math.Clamp(cfg.GoalBuyLimit, 0, MaxPurchases);
        priceCap = PurchasesLeft > 0 ? PermitPrice() : 0;
        SpentGil = SpentMgp = pendingCost = 0;
        OpenPlan(reviewed);
        Notice = "";
    }

    public static int RequiredSlots(BreedingStep step) =>
        GoalPlanner.SlotsNeeded(step, afterRetirement, expectedRacer != null);

    public static void End()
    {
        progress = null;
        approved = default;
        Current = null;
        owner = 0;
        Leveling = TrainingOnly = false;
        TrainingStats = [];
        expectedRacer = null;
        expectedCertificate = null;
        afterRetirement = null;
        canRetire = false;
    }

    // If the character, goal, or current bird changed outside the run, do not retire a different bird.
    public static bool MatchesActive(BreedingForm? selected)
    {
        var own = RaceChocobo.ReadAdult();
        return SamePlayer && canRetire && selected != null && own != null && expectedRacer != null &&
            GoalPlanner.Same(selected, own.Stock) && GoalPlanner.Same(expectedRacer, own.Stock) &&
            own.Rank >= ChocoboBreedingPlan.RetireRank && own.ActualMask >= 0 && GoalPlanner.Known(own.Stock, goal) &&
            !GoalPlanner.Achieved(own, goal) && expectedCertificate != null &&
            GoalPlanner.Same(own.Certificate(goal), expectedCertificate) &&
            GoalPlanner.CanFollow(afterRetirement, RaceChocobo.CheckSlot) && CanFundFollowUp();
    }

    private static string? TrainingIssue(BreedingStep step, int unitCap, int remaining)
    {
        if (!RaceChocobo.AreBagsLoaded) return "Unknown";
        if (!StableErrand.TryGetCost(step, out var cost)) return "Price";
        var issue = GoalTraining.PurchaseBlocker(cost, unitCap, remaining,
            cost == 0 || RaceChocobo.HasSpace(), cost == 0 || StableErrand.CanAfford(step, cost));
        if (issue != null) return issue;
        return !MappingTheRealm.Available && (cost > 0 || !StableErrand.IsAtTrainer) ? "Nav" : null;
    }

    private static bool SameRacer(GoalPlanner.Adult? own) =>
        SamePlayer && Leveling && own != null && expectedRacer != null &&
        GoalPlanner.Same(expectedRacer, own.Stock) && GoalPlanner.Achieved(own, goal);

    public static bool CanTrain(BreedingStep step, uint item, bool buy)
    {
        if (Current?.Step != step || step.Training is not { Sessions: > 0 } order || SessionsDone >= feedLimit ||
            !SameRacer(RaceChocobo.ReadAdult()) || NextTraining(TrainingStats) != order ||
            RaceChocobo.FeedId(order.Stat) != item || !RaceChocobo.AreBagsLoaded) return false;
        if (!buy) return StableErrand.Count(item) > 0;
        var price = StableErrand.PriceOf(item);
        return StableErrand.Count(item) == 0 && price > 0 && GoalTraining.PurchaseBlocker(price, feedPriceCap,
            FeedBudget - FeedSpent, RaceChocobo.HasSpace(), StableErrand.CanAfford(step, price)) == null;
    }

    public static void RecordFeedPurchase(int price)
    {
        FeedSpent += price;
        SpentMgp += price;
        C.UpdateStats(s=>s.Record("赛鸟培养 · 饲料",-price));
    }

    public static bool CanBuy(BreedingStep step)
    {
        if (!SamePlayer || !RaceChocobo.IsLoaded || PurchasesLeft <= 0 || CoversLeft <= 0 ||
            step is not { Kind: BreedingStepKind.BuyPermission, Number: 9, Selected: { } stock } ||
            stock.Female == step.Female || !RaceChocobo.HasSpace(RequiredSlots(step))) return false;

        var own = RaceChocobo.ReadAdult();
        if ((own == null) != (expectedRacer == null) || own != null && !GoalPlanner.Same(own.Stock, expectedRacer!))
            return false;
        return stock.SlotKey == uint.MaxValue
            ? own != null && GoalPlanner.Same(stock, own.Certificate(goal))
            : RaceChocobo.CheckSlot(stock);
    }

    private static bool CanFundFollowUp()
    {
        if (afterRetirement is not { Kind: BreedingStepKind.Cover, Selected: { } a, Partner: { } b }) return true;
        var fee = RaceChocobo.FeeAt(Math.Max(a.Pedigree, b.Pedigree));
        return fee > 0 && StableErrand.CanAfford(afterRetirement, fee);
    }

    public static BreedingStep? Plan()
    {
        if (!SamePlayer || !RaceChocobo.IsLoaded)
            return Halt("Unknown");
        var own = RaceChocobo.ReadAdult();
        if ((own == null) != (expectedRacer == null) || own != null && !GoalPlanner.Same(own.Stock, expectedRacer!))
            return Halt("Changed");
        var keepRacer = KeepsRacer(goal, own);
        if (Leveling && !keepRacer) return Halt("Changed");
        Leveling = keepRacer;
        if (Leveling) canRetire = false;
        if (!keepRacer && (!goal.Selection && !RaceChocobo.CanCover || !RaceChocobo.AreBagsLoaded || !MappingTheRealm.Available))
            return Halt("Unknown");
        if (!keepRacer) RaceChocobo.RefreshForms();
        var forms = keepRacer ? Array.Empty<BreedingForm>() : RaceChocobo.GetForms();
        var board = GoalPlanner.Assess(forms, goal);
        var choice = GoalPlanner.Next(own, forms, board, goal, DateTime.Now, CoversLeft, PurchasesLeft, canRetire,
            keepRacer ? NextTraining(TrainingStats) : null, TrainingOnly,
            allowParentLesson: approved.Parent.Skill != 0 && progress is { ParentTaught: false },
            canCover: RaceChocobo.CanCover);
        Current = choice;
        var step = choice.Step;
        afterRetirement = choice.AfterRetirement;
        Notice = Text(choice.Reason.ToString());
        if (step == null)
        {
            if (choice.Reason == GoalPlanner.Reason.Finished && progress != null && C.ChocoboRacing.BreedingPlans.Remove(owner))
                C.Save();
            Svc.Chat.Print($"[GildedWake] {Notice}");
            return null;
        }
        if (step.Kind == BreedingStepKind.Race) return step;
        if (step.Lesson != null)
        {
            var issue = LessonIssue(step, own);
            return issue == null ? step : Halt(issue);
        }
        if (step.Training != null)
        {
            if (SessionsDone >= feedLimit || !SameRacer(own)) return Halt("TrainingStopped");
            var issue = TrainingIssue(step, feedPriceCap, FeedBudget - FeedSpent);
            return issue == null ? step : Halt(issue);
        }
        if (!RaceChocobo.HasSpace(RequiredSlots(step))) return Halt("Full");
        if (step.Kind is BreedingStepKind.BuyPermission or BreedingStepKind.Cover &&
            (!StableErrand.TryGetCost(step, out pendingCost) || pendingCost <= 0 ||
                pendingCost > (step.Kind == BreedingStepKind.Cover ? RaceChocobo.FeeAt(9) : priceCap))) return Halt("Price");
        expectedCertificate = step.Kind == BreedingStepKind.Retire ? own?.Certificate(goal) : null;
        if (step.Kind == BreedingStepKind.Retire && !CanFundFollowUp()) return Halt("Funds");
        if (step.Kind == BreedingStepKind.Retire && !MatchesActive(step.Selected)) return Halt("Changed");
        if (step.Kind == BreedingStepKind.BuyPermission && (PurchasesLeft <= 0 || RaceChocobo.PermissionId(step.Number, step.Female) == 0))
            return Halt("Budget");
        if (step.Kind == BreedingStepKind.Cover && (CoversLeft <= 0 || step.Selected == null || step.Partner == null ||
            !RaceChocobo.CheckSlot(step.Selected) || !RaceChocobo.CheckSlot(step.Partner))) return Halt("Changed");
        youngBefore = forms.Count(f => f.Kind == FormKind.Fledgling);
        retiredBefore = forms.Count(f => f.Kind == FormKind.Retired);
        permissionsBefore = forms.Count(f => f.Kind == FormKind.Permission);
        if (expectedCertificate != null)
            matchingRetiredBefore = forms.Count(f => f.Kind == FormKind.Retired && GoalPlanner.MatchesBird(expectedCertificate, f, goal));
        if (step.Kind == BreedingStepKind.BuyPermission)
            matchingBoughtBefore = forms.Count(f => f.ItemId == RaceChocobo.PermissionId(step.Number, step.Female));
        return step;
    }

    private static BreedingStep? Halt(string key)
    {
        Notice = Text(key);
        Svc.Chat.PrintError($"[GildedWake] {Notice}");
        return null;
    }

    // Only advance when the expected inventory transition is visible. Ambiguous timeouts
    // must never launch a second paid errand.
    public static bool Complete(BreedingStep step)
    {
        if (!SamePlayer || !RaceChocobo.AreBagsLoaded || !RaceChocobo.IsLoaded) return false;
        var own = RaceChocobo.ReadAdult();
        if (step.Lesson is { } lesson)
        {
            if (!CorrectStudent(step, own) || own!.Learned != lesson.Skill) return false;
            MarkTaught(lesson);
            return true;
        }
        if (step.Training is { } order)
        {
            if (!SameRacer(own) || Current?.Step != step || !StableErrand.TrainingConfirmed(order)) return false;
            SessionsDone++;
            Svc.Log.Information($"[ChocoboBreeding] Training confirmed stat={order.Stat} remaining={RaceChocobo.Sessions} sessions={SessionsDone} feedMgp={FeedSpent}");
            return true;
        }
        RaceChocobo.RefreshForms();
        var forms = RaceChocobo.GetForms();
        switch (step.Kind)
        {
            case BreedingStepKind.Register:
                if (own == null || step.Selected is not { } f || !GoalPlanner.MatchesBird(f, own.Stock, goal) ||
                    forms.Count(x => x.Kind == FormKind.Fledgling) != youngBefore - 1) return false;
                expectedRacer = own.Stock;
                return true;
            case BreedingStepKind.Retire:
                if (own != null || expectedCertificate is not { } previous || forms.Count(x => x.Kind == FormKind.Retired) != retiredBefore + 1 ||
                    forms.Count(x => x.Kind == FormKind.Retired && GoalPlanner.MatchesBird(previous, x, goal)) != matchingRetiredBefore + 1) return false;
                expectedRacer = null;
                expectedCertificate = null;
                return true;
            case BreedingStepKind.Cover:
                if (forms.Count(x => x.Kind == FormKind.Proof) != 1) return false;
                SpentGil += pendingCost;
                C.UpdateStats(s=>s.Record("赛鸟培养 · 配种",0,-pendingCost));
                CoversLeft--;
                return true;
            case BreedingStepKind.Collect:
                return !forms.Any(x => x.Kind == FormKind.Proof) && forms.Count(x => x.Kind == FormKind.Fledgling) == youngBefore + 1;
            case BreedingStepKind.BuyPermission:
                if (forms.Count(x => x.Kind == FormKind.Permission) != permissionsBefore + 1 ||
                    forms.Count(x => x.ItemId == RaceChocobo.PermissionId(step.Number, step.Female)) != matchingBoughtBefore + 1) return false;
                SpentMgp += pendingCost;
                C.UpdateStats(s=>s.Record("赛鸟培养 · 配种许可证",-pendingCost));
                PurchasesLeft--;
                return true;
            default:
                return false;
        }
    }
}
