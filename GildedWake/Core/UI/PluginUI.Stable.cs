// SPDX-License-Identifier: AGPL-3.0-or-later
using Saucy.ChocoboBreeding;
using Saucy.ChocoboRacing;
using System;
using System.Collections.Generic;
using System.Linq;
using static Saucy.ChocoboBreeding.GoalRun;

namespace Saucy;

public unsafe partial class PluginUI
{
    private static void EditGoal(Action edit)
    {
        edit();
        ResetGoalPreview();
        C.Save();
    }

    private static TrainingPlan Training(bool enabled, GoalPlanner.Adult? finalBird, GoalTraining? next)
    {
        var stats = GoalTraining.Stats(enabled, RaceChocobo.TrainedStats);
        string[] titles = [.. Enumerable.Range(0, 5).Select(StatName)];
        bool balanced = RaceCfg.TrainRecommendedStats || RaceCfg.TrainedStats.Count == 0;
        Flag Select(int i) => new(!balanced && RaceCfg.TrainedStats.Contains(i), on => EditGoal(() =>
        {
            if (balanced) RaceCfg.TrainedStats.Clear();
            RaceCfg.TrainedStats.Remove(i);
            if (on) RaceCfg.TrainedStats.Add(i);
            RaceCfg.TrainRecommendedStats = RaceCfg.TrainedStats.Count == 0;
        }));
        return new(new(enabled, v => EditGoal(() => RaceCfg.AutoTrain = v)), titles, Select,
            stats.Length == 5 ? Text("Balanced") : string.Join(" · ", stats.Select(i => titles[i])),
            enabled ? TrainingLimit(finalBird, stats) : 0, enabled ? StableErrand.FeedPriceLimit(stats) : 0,
            next == null ? null : FeedNote(next));
    }

    private static string? FeedNote(GoalTraining order)
    {
        if (!RaceChocobo.AreBagsLoaded) return null;
        var feed = RaceChocobo.FeedId(order.Stat);
        string source = StableErrand.Count(feed) > 0 ? Text("Owned") : Loc.Format(Text("BuyFeed"), StableErrand.PriceOf(feed));
        return $"{Text("Train")}　{StatName(order.Stat)} · {source}";
    }

    private void DrawStarryStable()
    {
        var view = _view!;
        RaceChocobo.RequestIfMissing();
        var own = RaceChocobo.ReadAdult();
        if (BreedingRun.IsRunning || StableErrand.IsRunning || PermissionDiscard.IsRunning)
        {
            retirement.Reset();
            view.StableStatus(ReadProgress());
            if (RaceChocobo.IsLoaded) DrawStarryPassport(view, own);
            return;
        }
        if (!RaceChocobo.IsLoaded)
        {
            retirement.Reset();
            view.StableNotice(ChocoboDataMissingText, ChocoboRacingSession.IsEnabled);
            if (RaceChocobo.AreBagsLoaded)
            {
                var inventory = RaceChocobo.GetForms();
                view.DocumentsPage(ReadDocuments(inventory, null));
            }
            return;
        }
        CheckGoalOwner(own);
        bool pedigree = raisingMode == RaisingMode.Pedigree && own?.Stock.Pedigree != ChocoboBreedingPlan.MaxPedigree;
        var goal = Configured(raisingMode != RaisingMode.Breed);
        bool keep = !pedigree && KeepsRacer(goal, own);
        var forms = RaceChocobo.AreBagsLoaded ? RaceChocobo.GetForms() : [];
        int covers = Math.Clamp(RaceCfg.GoalCoverLimit, 1, MaxCovers);
        int buys = Math.Clamp(RaceCfg.GoalBuyLimit, 0, MaxPurchases);
        string? blocker = null;
        var choice = pedigree ? null : EvaluateGoal(own, goal, keep, goal.LevelOnly ? [] : forms, covers, buys, out blocker);
        bool finished = choice?.Reason == GoalPlanner.Reason.Finished;
        bool train = RaceCfg.AutoTrain ?? (pedigree && RaceChocobo.TrainedStats.Count > 0);
        string? note = finished ? Text("Finished") : !keep || own == null ? null :
            raisingMode == RaisingMode.Pedigree ? "当前赛鸟已达 G9，直接练到 50 级。" :
            raisingMode == RaisingMode.Breed ? "当前赛鸟已经达标，保留赛鸟并继续练级。" : null;
        if (Notice.Length > 0 && (choice == null || Notice != Text(choice.Reason.ToString())))
            note = string.IsNullOrEmpty(note) ? Notice : note + "\n" + Notice;
        var feed = blocker == null ? choice?.Step?.Training : null;
        bool hasTraining = keep && RaceCfg.AutoTrain == true && NextTraining(ConfiguredStats) != null;
        string start = !hasTraining ? Text("StartRace") : own?.Rank == ChocoboBreedingPlan.MaxRank ? Text("TrainNow") : "开始训练并练级";
        bool canStart = keep && !finished && blocker == null && choice?.Step != null;
        void Raise(bool trainingOnly)
        {
            if (!canStart || goal != Configured(raisingMode != RaisingMode.Breed)) return;
            Begin(goal, own, false, trainingOnly);
            ResetAfterStart();
        }

        var training = Training(train, keep ? own : null, feed);
        var raceButton = GoToRaces();
        var plan = new StablePlan(raisingMode,
            new(RaisingNames[(int)raisingMode], RaisingNames, i => { raisingMode = (RaisingMode)i; ResetGoalPreview(); }),
            training, ReadFeathers(goal.Colour, own, forms), new(goal.RequirePerfect, on => EditGoal(() => RaceCfg.GoalRequirePerfect = on)),
            keep ? null : new(new(RaceCfg.GatesWhileWaiting, on => EditGoal(() => RaceCfg.GatesWhileWaiting = on)),
                new(covers, 1, MaxCovers, n => EditGoal(() => RaceCfg.GoalCoverLimit = n)),
                new(buys > 0, on => EditGoal(() => RaceCfg.GoalBuyLimit = on ? 12 : 0)),
                new(buys, 1, MaxPurchases, n => EditGoal(() => RaceCfg.GoalBuyLimit = n))),
            raisingMode != RaisingMode.Pedigree ? null : new(
                new(Math.Clamp(RaceCfg.PermissionsPerPedigree, 1, 20), 1, 20, n => EditGoal(() => RaceCfg.PermissionsPerPedigree = n)),
                new(RaceCfg.DiscardLeftoverPermissions, on => EditGoal(() => RaceCfg.DiscardLeftoverPermissions = on)),
                new(RaceCfg.DiscardOldFormsWhenDone, on => EditGoal(() => RaceCfg.DiscardOldFormsWhenDone = on))),
            ReadRegistration(), keep, note, finished ? null : blocker,
            finished || ChocoboRacingSession.IsEnabled ? raceButton : new("Raise", start, canStart ? () => Raise(false) : null, true),
            canStart && feed != null && own?.Rank < ChocoboBreedingPlan.MaxRank ? new("TrainNow", Text("TrainNow"), () => Raise(true)) : null);
        view.StableDesk(plan);

        // Recompute after an edit, before offering any spending or retirement action.
        if (BreedingRun.IsRunning || plan.Mode != raisingMode || (!pedigree && previewAt == 0)) return;
        if (!keep)
        {
            var step = pedigree ? BreedingRun.UpcomingStep : choice?.AfterRetirement ?? choice?.Step;
            var review = pedigree ? ReviewPedigree(own, forms, step) : ReviewGoal(own, forms, goal, choice!, covers, buys, blocker);
            view.ReviewPair(review, RaceChocobo.AreBagsLoaded ? ReadDocuments(forms, step) : null);
            return;
        }
        DrawStarryPassport(view, own);
        if (RaceChocobo.AreBagsLoaded) view.DocumentsPage(ReadDocuments(forms, null));

        Key GoToRaces() => new("ToRace", ChocoboRacingSession.IsEnabled ? "查看比赛" : "返回比赛", () => _stars.Requested = NavItem.ChocoboRacing, true);
    }

    private static StableProgress ReadProgress()
    {
        bool discard = PermissionDiscard.IsRunning && !BreedingRun.IsRunning;
        string title = discard ? "清理旧证书" : Leveling ? TrainingOnly ? "自动训练" : TrainingStats.Length > 0 ? "自动训练和比赛" : "自动练级" :
            Active ? "配种与巡回" : "单步办理";
        string status = discard ? "正在处理背包中的旧证书。" : Loc.T(BreedingRun.IsRunning ? BreedingRun.Status : StableErrand.Status);
        var lines = new List<string>();
        StablePrice[] quote = [];
        Forecast? forecast = null;
        if (Leveling)
        {
            bool confirming = Current?.Step?.Training != null && StableErrand.ConfirmingTraining;
            if (confirming) status = Text("Verifying");
            if (TrainingStats.Length > 0)
            {
                string focus = TrainingStats.Length == 5 ? Text("Balanced") : string.Join(" · ", TrainingStats.Select(StatName));
                lines.Add($"{focus}　已训练 {SessionsDone} 次");
                if (!confirming && RaceChocobo.IsLoaded && Current?.Step?.Training is { } order &&
                    order.Sessions == RaceChocobo.Sessions && FeedNote(order) is { } note) lines.Add(note);
                else if (Current?.Step?.Kind == BreedingStepKind.Race && RaceChocobo.IsLoaded)
                    lines.Add(Text(NextTraining(TrainingStats) == null ? "AtCap" : "AfterRank"));
            }
        }
        else if (!discard)
        {
            if (RaceChocobo.AreBagsLoaded)
                forecast = ReadOdds(Active ? Current?.Step : StableErrand.CurrentStep, Active ? CoversLeft : 1,
                    RaceChocobo.GetForms(), Active ? Target : new(0));
            if (Active)
            {
                lines.Add("目标羽色　" + (Target.Colour == 0 ? Text("Any") : ColourLabel(Target.Colour)));
                if (Current is { Step.Kind: not (BreedingStepKind.Race or BreedingStepKind.Wait) } current)
                    quote = GoalCosts(current, Target, CoversLeft, PurchasesLeft, true);
                quote = [.. quote, new(Text("Spent"), SpentGil, SpentMgp)];
                lines.Add(Loc.Format(Text("Remaining"), CoversLeft, PurchasesLeft));
            }
        }
        return new(title, Leveling, status, [.. lines], quote, forecast, Leveling ? FeedSpent : 0, Leveling ? FeedBudget : 0,
            new("StopStable", "停止", () =>
            {
                if (BreedingRun.IsRunning) BreedingRun.Stop();
                else if (PermissionDiscard.IsRunning) PermissionDiscard.Stop();
                else StableErrand.Stop();
                SetNotice(Text("StopNotice"));
                ResetAfterStart();
            }, Stop: true));
    }
}
