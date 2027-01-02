// SPDX-License-Identifier: AGPL-3.0-or-later
using Saucy.IPC;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Saucy.ChocoboBreeding;

internal static partial class GoalRun
{
    private static SelectionProgress? progress;
    private static SkillQuote approved;
    internal static SelectionProgress? SavedPlan =>
        Svc.PlayerState.ContentId is > 0 and var id ? C.ChocoboRacing.BreedingPlans.GetValueOrDefault(id) : null;

    internal static SelectionProgress? SavedFor(GoalPlanner.Goal target) =>
        target.Selection && SavedPlan is { } saved && saved.Matches(target) ? saved : null;

    internal static void ClearPlan()
    {
        if (!Active && Svc.PlayerState.ContentId != 0 && C.ChocoboRacing.BreedingPlans.Remove(Svc.PlayerState.ContentId))
            C.Save();
    }

    internal static SkillQuote QuoteSkills(GoalPlanner.Goal target, GoalPlanner.Adult? own, IReadOnlyList<BreedingForm> forms)
    {
        if (!target.Selection || target.LevelOnly) return default;
        if (!RaceChocobo.AreBagsLoaded) return new(default, default, Text("Unknown"));
        var saved = SavedFor(target);
        int grade = GoalPlanner.Grade(own, forms);
        int left = saved?.CoversLeft(C.ChocoboRacing.GoalCoverLimit) ?? C.ChocoboRacing.GoalCoverLimit;
        int grades = GoalPlanner.TrainingGrades(own, forms, left);
        if (!target.SkillFilter && grades == 0) return default;
        // A permit in the bag today can be consumed on the way to G9.
        // Reserve the option now, then check the real parents before teaching.
        bool source = grade == ChocoboBreedingPlan.MaxPedigree && target.Ability != 0 && forms.Any(f => f.Ability == target.Ability &&
            GoalPlanner.ForSelection(f) && GoalPlanner.Known(f, target));
        return SkillQuote.Estimate(target, own, source, saved, StableErrand.Count(RaceChocobo.LetheWater),
            StableErrand.PriceOf(RaceChocobo.LetheWater),
            id => RaceChocobo.ManualFor(id) is > 0 and var item && StableErrand.Count(item) > 0,
            id => StableErrand.PriceOf(RaceChocobo.ManualFor(id)), grades, StableErrand.Count(RaceChocobo.DressageManual),
            futureParent: own == null || grade < ChocoboBreedingPlan.MaxPedigree);
    }

    private static void OpenPlan(SkillQuote reviewed)
    {
        approved = reviewed;
        progress = null;
        if (!goal.Selection || TrainingOnly) return;
        var cfg = C.ChocoboRacing;
        progress = SavedFor(goal) ?? SelectionProgress.For(goal);
        cfg.BreedingPlans[owner] = progress;
        progress.CoverLimit = Math.Clamp(cfg.GoalCoverLimit, 1, MaxCovers);
        progress.BuyLimit = Math.Clamp(cfg.GoalBuyLimit, 0, MaxPurchases);
        CoversLeft = progress.CoversLeft(CoverLimit);
        PurchasesLeft = progress.PermitsLeft(PurchasesLeft);
        SpentGil = progress.Gil;
        SpentMgp = progress.Mgp;
        C.Save();
    }

    // Record charged attempts at confirmation. A receipt may still be in flight
    // when a player exits. Live state, never the saved counters, decides the next action.
    internal static bool RecordCharge(BreedingStep step, StableAction action, int price)
    {
        if (!SamePlayer || Current?.Step != step || progress == null) return false;
        bool reserved = action switch
        {
            StableAction.Cover or StableAction.BuyPermission => pendingCost == price &&
                progress.ReservePair(action == StableAction.BuyPermission, price),
            StableAction.BuyManual or StableAction.BuyLethe when step.Lesson is { } order =>
                approved.For(order).Allows(order, action == StableAction.BuyLethe, price, progress) &&
                progress.Reserve(order, action == StableAction.BuyLethe, price),
            _ => false
        };
        if (reserved) C.Save();
        return reserved;
    }

    internal static void LessonPaid(bool water, int price)
    {
        SpentMgp += price;
        C.UpdateStats(s => s.Record(water ? "赛鸟培养 · 遗忘水" : "赛鸟培养 · 教材", -price));
    }

    private static bool CorrectStudent(BreedingStep step, GoalPlanner.Adult? own)
    {
        if (!SamePlayer || Current?.Step != step || step.Lesson is not { } order || own == null ||
            step.Selected == null || expectedRacer == null || !GoalPlanner.Same(expectedRacer, own.Stock) ||
            !GoalPlanner.Same(step.Selected, own.Stock) || !RaceChocobo.AreBagsLoaded ||
            !GoalPlanner.Valid(own.Stock) || !GoalPlanner.Known(own.Stock, goal) || own.ActualMask < 0 ||
            approved.For(order).Skill != order.Skill || order.Skill == 0 ||
            RaceChocobo.Family(order.Skill)?.Contains(own.Stock.Ability) == true) return false;
        if (order.Experience)
            return goal.Selection && !Leveling && canRetire && order.Skill == GoalPlanner.ExperienceIII &&
                order.Generation == own.Stock.Pedigree && (approved.Experience.Grades & order.Bit) != 0 &&
                own.Rank is > 0 and < ChocoboBreedingPlan.RetireRank && CoversLeft > 0;
        if (!order.Parent) return order.Skill == goal.Learned && SameRacer(own);
        return !Leveling && canRetire && own.Stock.Pedigree == ChocoboBreedingPlan.MaxPedigree && own.Rank >= ChocoboBreedingPlan.RetireRank &&
            order.Skill == goal.Ability && !GoalPlanner.Achieved(own, goal) && CoversLeft > 0 &&
            GoalPlanner.CanFollow(afterRetirement, RaceChocobo.CheckSlot) && CanFundFollowUp();
    }

    internal static bool CanTeach(BreedingStep step, StableAction action)
    {
        if (step.Lesson is not { } order || progress == null || progress.Taught(order) ||
            !CorrectStudent(step, RaceChocobo.ReadAdult())) return false;
        var limit = approved.For(order);
        var manual = RaceChocobo.ManualFor(order.Skill);
        var learned = RaceChocobo.LearnedAbility;
        if (manual == 0 || learned != 0 && (learned != order.Previous || !limit.MayUseWater)) return false;
        bool water = StableErrand.Count(RaceChocobo.LetheWater) > 0;
        bool book = StableErrand.Count(manual) > 0;
        if (action != order.Action(learned, water, book)) return false;
        if (action == StableAction.Teach) return learned == 0 && book;
        if (action == StableAction.Unlearn) return order.MayForget(learned, water, book);
        if (action is not (StableAction.BuyManual or StableAction.BuyLethe)) return false;
        bool buyWater = action == StableAction.BuyLethe;
        int price = StableErrand.PriceOf(buyWater ? RaceChocobo.LetheWater : manual);
        return limit.Allows(order, buyWater, price, progress) && RaceChocobo.HasSpace() &&
            StableErrand.CanAfford(step, price);
    }

    private static string? LessonIssue(BreedingStep step, GoalPlanner.Adult? own)
    {
        if (step.Lesson is not { } order || progress == null || progress.Taught(order) ||
            !CorrectStudent(step, own) || order.Previous != RaceChocobo.LearnedAbility) return "Changed";
        var limit = approved.For(order);
        var manual = RaceChocobo.ManualFor(order.Skill);
        if (manual == 0 || !StableErrand.TryGetCost(step, out int cost)) return "Price";
        bool needBook = StableErrand.Count(manual) == 0;
        bool needWater = order.Previous != 0 && StableErrand.Count(RaceChocobo.LetheWater) == 0;
        if (order.Previous != 0 && !limit.MayUseWater ||
            needBook && !limit.Allows(order, false, StableErrand.PriceOf(manual), progress) ||
            needWater && !limit.Allows(order, true, StableErrand.PriceOf(RaceChocobo.LetheWater), progress))
            return "LessonLimit";
        if (cost > 0 && !StableErrand.CanAfford(step, cost)) return "Funds";
        int slots = (needBook ? 1 : 0) + (needWater ? 1 : 0);
        if (slots > 0 && !RaceChocobo.HasSpace(slots)) return "Full";
        return !MappingTheRealm.Available && (cost > 0 || !StableErrand.IsAtTrainer) ? "Nav" : null;
    }

    internal static void MarkTaught(Lesson lesson)
    {
        if (!SamePlayer || progress == null || Current?.Step?.Lesson != lesson) return;
        if (progress.Taught(lesson)) return;
        progress.MarkTaught(lesson);
        C.Save();
    }
}
