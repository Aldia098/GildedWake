using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using Saucy.ChocoboBreeding;
using Saucy.ChocoboRacing;
using static Saucy.ChocoboBreeding.GoalRun;

namespace Saucy;

public unsafe partial class PluginUI
{
    private static void StableModes()
    {
        foreach (var mode in new[] { RaisingMode.OnlyRace, RaisingMode.Breed, RaisingMode.Pedigree })
        {
            if (!ImGui.Selectable(ModeLabel(mode), raisingMode == mode)) continue;
            raisingMode = mode;
            ResetGoalPreview();
        }
    }

    private void DrawStarryStable()
    {
        var view = _view!;
        RaceChocobo.RequestIfMissing();
        var own = RaceChocobo.ReadAdult();
        if (ChocoboRacingSession.IsEnabled && !BreedingRun.IsRunning &&
            ImGui.Button($"{RaceText("ViewRace")}###ViewRace"))
            OpenPage(NavItem.ChocoboRacing);

        if (BreedingRun.IsRunning || StableErrand.IsRunning || PermissionDiscard.IsRunning)
        {
            view.BesideScene(NavItem.ChocoboBreeding, DrawRunProgress, Leveling ? 324 : 396,
                Leveling ? "训练与练级" : "配对与巡回");
            if (RaceChocobo.IsLoaded) DrawStarryPassport(view, own);
            return;
        }
        if (!RaceChocobo.IsLoaded)
        {
            view.BesideScene(NavItem.ChocoboBreeding, () =>
            {
                ImGui.TextWrapped(ChocoboDataMissingText);
                if (raisingMode == RaisingMode.Breed && RaceChocobo.AreBagsLoaded)
                    DrawStarForecast(null, 0, RaceChocobo.GetForms(), Configured(false));
            }, 324, "等待读取赛鸟资料");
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
        var stats = GoalTraining.Stats(train, RaceChocobo.TrainedStats);
        string focus = stats.Length == 5 ? Text("Balanced") : string.Join(" · ", stats.Select(StatName));
        int price = train ? StableErrand.FeedPriceLimit(stats) : 0;
        int remaining = train ? TrainingLimit(keep ? own : null, stats) : 0;
        string budget = price > 0 ? $"预计还可训练 {remaining} 次  ·  饲料最多 {price * remaining:N0} 金碟币  ·  每份上限 {price:N0} 金碟币" : "";
        string limits = $"最多 {covers} 胎  ·  " + (buys > 0 ? $"可补 {buys} 张" : "只用背包证书");
        string note = finished ? Text("Finished")
            : !keep || own == null ? ""
            : raisingMode == RaisingMode.Pedigree ? "当前赛鸟已达 G9，直接练到 50 级。"
            : raisingMode == RaisingMode.Breed ? "当前赛鸟已经达标，保留赛鸟并继续练级。" : "";
        var dye = RaceChocobo.FeatherColours.FirstOrDefault(c => c.RowId == goal.Colour);
        bool willTrain = keep && RaceCfg.AutoTrain == true && NextTraining(stats) != null;
        string start = !willTrain ? Text("StartRace") : own?.Rank == ChocoboBreedingPlan.MaxRank ? Text("TrainNow") : "开始训练并练级";
        var plan = new StablePlan(raisingMode, goal.Colour == 0 ? "不限羽色" : ColourLabel(goal.Colour),
            dye.RowId > 0 ? dye.Color & 0xffffffu : null, goal.RequirePerfect, keep, train,
            RaceCfg.GatesWhileWaiting, focus, budget, limits, note, finished ? null : blocker, start, finished,
            choice?.Step?.Training != null && own?.Rank < ChocoboBreedingPlan.MaxRank && blocker == null, !keep || own != null);
        var action = view.StableDesk(plan, StableModes, () => FeatherChoices(forms, own), DrawTrainingSelection,
            () => { DrawBuyOption(); DrawCoverSettings(); });

        switch (action)
        {
            case StableAction.Perfect:
                RaceCfg.GoalRequirePerfect = !plan.Perfect;
                break;
            case StableAction.Train:
                RaceCfg.AutoTrain = !plan.Train;
                break;
            case StableAction.Wait:
                RaceCfg.GatesWhileWaiting = !plan.Wait;
                break;
            case StableAction.Race:
                OpenPage(NavItem.ChocoboRacing);
                return;
            case StableAction.Start:
            case StableAction.TrainOnly:
                if (keep && blocker == null && choice?.Step != null)
                {
                    Begin(goal, own, false, trainingOnly: action == StableAction.TrainOnly);
                    ResetAfterStart();
                }
                return;
        }
        if (action != StableAction.None)
        {
            ResetGoalPreview();
            C.Save();
        }
        // An edit invalidates the cached plan. Keep the passport visible during the
        // transition, but do not submit an old quote or enable its confirmation.
        bool edited = action != StableAction.None || plan.Mode != raisingMode ||
            goal != Configured(raisingMode != RaisingMode.Breed) || !pedigree && previewAt == 0;
        bool inlineForms = false;
        if (!edited && Notice.Length > 0 && (choice == null || Notice != Text(choice.Reason.ToString())))
            ImGui.TextWrapped(Notice);
        if (!edited && pedigree)
        {
            view.Section("PedigreePlan", 358, () =>
            {
                DrawPedigreePlan();
                if (!BreedingRun.IsRunning && !StableErrand.IsRunning && RaceChocobo.AreBagsLoaded) DrawSingleSteps();
            });
        }
        else if (!edited && !keep && choice != null)
        {
            inlineForms = DrawStarryForecast(view, own, forms, goal, choice, covers, buys, blocker);
        }
        else if (!edited && choice?.Step?.Training is { } order && blocker == null) DrawNextFeed(order);

        DrawStarryPassport(view, own);
        if (!inlineForms && RaceChocobo.AreBagsLoaded && !BreedingRun.IsRunning && !StableErrand.IsRunning && !PermissionDiscard.IsRunning)
            view.Certificates(forms.Count, GuideForms);
    }

    private static void GuideForms()
    {
        DrawBreedingForms();
        DrawDiscardOldForms();
    }

    private static ParentInfo GuideParent(BreedingForm parent)
    {
        var dye = RaceChocobo.FeatherColours.FirstOrDefault(c => c.RowId == parent.Colour);
        string side = parent.Female ? "母鸟" : "父鸟";
        return new($"{side}  G{parent.Pedigree} · {BagLabel(parent)}", ColourLabel(parent.Colour),
            dye.RowId > 0 ? dye.Color & 0xffffffu : null, () => $"{StockLabel(parent)}\n{StockGenes(parent)}".TrimEnd());
    }

    private static bool DrawStarryForecast(StarryView view, GoalPlanner.Adult? own, IReadOnlyList<BreedingForm> forms,
        GoalPlanner.Goal goal, GoalPlanner.Decision choice, int covers, int buys, string? blocker)
    {
        // Keep the live stock, cost and permanent-retirement checks together. Only this
        // explicit confirmation can authorize replacement of an existing racer.
        if (blocker == null && !ChocoboRacingSession.IsEnabled && !ChocoboRacingSession.IsInRace &&
            StarOdds.ForDisplay(choice.Step, forms, StarTracker.History, goal) is { NextPair: { } pair } forecast)
        {
            var info = new PairInfo(GuideParent(pair.Father), GuideParent(pair.Mother),
                StarPercent(pair.Registered), goal.Colour == 0 ? "不限" : StarPercent(pair.Colour),
                StarPercent(pair.Success), ForecastHelp(forecast, covers, goal));
            view.PairForecast(info, forms.Count, GuideForms, () => Review(true));
            return true;
        }
        view.Section("PairReview", choice.Step == null ? 235 : 445, () => Review(false));
        return false;

        void Review(bool parentsShown)
        {
            if (!parentsShown && (blocker == null || choice.Step?.Kind != BreedingStepKind.Cover))
                DrawStarForecast(choice.Step, covers, forms, goal);
            if (blocker != null) SaucyTheme.TextWarningWrapped(blocker);
            else DrawRecommendation(choice, goal, parentsShown);
            if (choice.Step != null)
            {
                DrawGoalCost(choice, goal, covers, buys);
                ImGui.TextWrapped(Text("Consent"));
                if (own != null) Widgets.CheckRow(Text("Approve"), ref approveCurrent);
            }
            bool enabled = blocker == null && choice.Step != null && (own == null || approveCurrent);
            using (ImRaii.Disabled(!enabled))
            {
                if (Widgets.PrimaryButton($"{Text("Start")}###StartGoalRun") && enabled)
                {
                    Begin(goal, own, approveCurrent);
                    ResetAfterStart();
                }
            }
            if (!GoalRun.Active && RaceChocobo.AreBagsLoaded) DrawSingleSteps();
        }
    }
}
