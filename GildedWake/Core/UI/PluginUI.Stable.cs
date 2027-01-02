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
    private static void EditGoal(Action edit, bool affectsLessons = true)
    {
        edit();
        ResetGoalPreview(affectsLessons);
        C.Save();
    }

    private static GoalPlanner.Goal SelectionGoal(RaisingMode mode) => Configured(mode != RaisingMode.Breed);

    private static Heredity? ReadHeredity(GoalPlanner.Goal goal, bool learned, GoalPlanner.Adult? own,
        IReadOnlyList<BreedingForm> forms)
    {
        if (!goal.Selection) return null;
        byte selected = learned ? goal.Learned : goal.Ability;
        var excluded = learned ? goal.InheritedFamily : goal.LearnedFamily;
        var names = RaceChocobo.Abilities;
        string name = selected == 0 ? "不限技能" : names.GetValueOrDefault(selected, "请重新选择");
        bool Available(byte id) => own?.Learned == id || (learned
            ? RaceChocobo.AreBagsLoaded && RaceChocobo.ManualFor(id) is > 0 and var item && StableErrand.Count(item) > 0
            : own?.Stock.Ability == id || forms.Any(f => f.Ability == id && (f.Kind == FormKind.Fledgling || GoalPlanner.CanBreed(f))));
        InheritedSkill[] List() => [.. names.Where(row => excluded?.Contains(row.Key) != true)
            .Select(row => new InheritedSkill(row.Key, row.Value, Available(row.Key)))];
        void Set(byte id)
        {
            if (raisingMode != RaisingMode.Breed || id != 0 && (!names.ContainsKey(id) || excluded?.Contains(id) == true)) return;
            EditGoal(() =>
            {
                if (learned) RaceCfg.GoalLearned = id;
                else RaceCfg.GoalAbility = id;
            });
        }
        return new(selected, name, List, Set);
    }

    private static Key? ResumePlan(GoalPlanner.Goal goal, SelectionProgress? saved, ref string? note)
    {
        if (!goal.Selection || SavedPlan is not { } last) return null;
        if (saved == null)
        {
            note = "上轮进度已保存。开始新目标会替换上轮记录。";
            return new("RestoreSelection", "恢复上轮目标", () => RestoreSelection(last));
        }
        string usage = $"本轮已配 {saved.Covers} 胎 · 补证 {saved.Permits} 张 · 选育和技能已计 {saved.Mgp:N0} 金碟币、{saved.Gil:N0} 金币";
        if (saved.ParentTaught) usage += " · 已传授亲鸟技能";
        note = string.IsNullOrEmpty(note) ? usage : usage + "\n" + note;
        return new("ResetSelection", confirmReset ? "确认清零本轮次数和费用" : "重新计数", () =>
        {
            if (!confirmReset) { confirmReset = true; return; }
            if (SavedFor(goal) != saved) return;
            ClearPlan();
            ResetGoalPreview();
        }, Hint: "继续选育会沿用本轮已用次数。重新计数不会动赛鸟和背包。");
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
        }, affectsLessons: false));
        return new(new(enabled, v => EditGoal(() => RaceCfg.AutoTrain = v, affectsLessons: false)), titles, Select,
            stats.Length == 5 ? Text("Balanced") : string.Join(" · ", stats.Select(i => titles[i])),
            enabled ? TrainingLimit(finalBird, stats) : 0, enabled ? StableErrand.FeedPriceLimit(stats) : 0,
            next == null ? null : FeedNote(next));
    }

    private static StablePrice[] SelectionItems(SkillQuote quote, TrainingPlan training, bool keep)
    {
        var items = new List<StablePrice>(4);
        void Lesson(string stage, LessonLimit lesson)
        {
            if (lesson.Skill == 0) return;
            var parts = new List<string>(2);
            if (lesson.Manual > 0 && lesson.Books > 0) parts.Add($"教材 × {lesson.Books}");
            if (lesson.Water > 0 && lesson.Bottles > 0) parts.Add($"遗忘水 × {lesson.Bottles}");
            items.Add(new($"{stage} · {RaceChocobo.AbilityName(lesson.Skill)}", Mgp: lesson.Total,
                Note: parts.Count == 0 ? null : string.Join("、", parts)));
        }
        Lesson("G9 前练级", quote.Experience);
        Lesson("退役前传承", quote.Parent);
        Lesson("达标后学习", quote.Final);
        if (training.Enabled.On && training.Remaining > 0 && training.Price > 0 && RaceChocobo.AreBagsLoaded)
        {
            var feed = GoalTraining.EstimateFeed(keep ? RaceChocobo.StatPercents : new int[5], ConfiguredStats,
                training.Remaining, i => StableErrand.Count(RaceChocobo.FeedId(i)), i => StableErrand.PriceOf(RaceChocobo.FeedId(i)));
            items.Add(new("达标后训练", Mgp: feed.Total, Note: feed.Units > 0 ? $"3 级饲料 × {feed.Units}" : null));
        }
        return [.. items];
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
        var goal = SelectionGoal(raisingMode);
        var forms = RaceChocobo.AreBagsLoaded ? RaceChocobo.GetForms() : [];
        bool pedigree = raisingMode == RaisingMode.Pedigree && own?.Stock.Pedigree != ChocoboBreedingPlan.MaxPedigree;
        bool keep = !pedigree && KeepsRacer(goal, own);
        int covers = Math.Clamp(RaceCfg.GoalCoverLimit, 1, MaxCovers);
        int buys = Math.Clamp(RaceCfg.GoalBuyLimit, 0, MaxPurchases);
        var saved = SavedFor(goal);
        int left = saved?.CoversLeft(covers) ?? covers;
        int permits = saved?.PermitsLeft(buys) ?? buys;
        var quote = QuoteSkills(goal, own, forms);
        string? blocker = null;
        var choice = pedigree ? null : EvaluateGoal(own, goal, keep, goal.LevelOnly ? [] : forms, left, permits, quote, out blocker);
        bool finished = choice?.Reason == GoalPlanner.Reason.Finished;
        bool train = RaceCfg.AutoTrain ?? (pedigree && RaceChocobo.TrainedStats.Count > 0);
        string? note = finished ? Text("Finished") : !keep || own == null ? null :
            raisingMode == RaisingMode.Pedigree ? "当前赛鸟已达 G9，直接练到 50 级。" :
            choice?.Reason == GoalPlanner.Reason.TeachFinal ? Text("TeachFinal") :
            raisingMode == RaisingMode.Breed ? "当前赛鸟已经达标，保留赛鸟并继续练级。" : null;
        var reset = ResumePlan(goal, saved, ref note);
        if (Notice.Length > 0 && (choice == null || Notice != Text(choice.Reason.ToString())))
            note = string.IsNullOrEmpty(note) ? Notice : note + "\n" + Notice;
        Flag? approve = null;
        if (quote.Required && blocker == null && choice?.Step != null)
            approve = lessons.Bind($"{previewOwner}/{own?.Stock.Identity}/{own?.Learned}/{goal}/{quote}/{covers}/{buys}");
        else lessons.Reset();
        bool confirmed = !quote.Required || approve is { On: true };
        var feed = blocker == null ? choice?.Step?.Training : null;
        bool hasTraining = keep && RaceCfg.AutoTrain == true && NextTraining(ConfiguredStats) != null;
        string start = choice?.Reason == GoalPlanner.Reason.TeachFinal ? "学习后天技能" :
            !hasTraining ? Text("StartRace") : own?.Rank == ChocoboBreedingPlan.MaxRank ? Text("TrainNow") : "开始训练并练级";
        if (saved != null && keep) start = "继续选育";
        bool canStart = keep && !finished && blocker == null && choice?.Step != null && confirmed;
        void Raise(bool trainingOnly)
        {
            if (!canStart || !pedigree && previewAt == 0 || goal != SelectionGoal(raisingMode) ||
                quote.Required && !lessons.Approved) return;
            Begin(goal, own, false, trainingOnly, quote);
            ResetAfterStart();
        }

        var training = Training(train, keep ? own : null, feed);
        StablePrice[] items = goal.Selection && quote.Issue == null ? SelectionItems(quote, training, keep) : [];
        var raceButton = GoToRaces();
        var plan = new StablePlan(raisingMode,
            new(RaisingNames[(int)raisingMode], RaisingNames, i => { raisingMode = (RaisingMode)i; ResetGoalPreview(); }),
            training, ReadFeathers(goal.Colour, own, forms), new(goal.RequirePerfect, on => EditGoal(() => RaceCfg.GoalRequirePerfect = on)),
            keep ? null : new(new(RaceCfg.GatesWhileWaiting, on => EditGoal(() => RaceCfg.GatesWhileWaiting = on, affectsLessons: false)),
                new(covers, 1, MaxCovers, n => EditGoal(() => RaceCfg.GoalCoverLimit = n)),
                new(buys > 0, on => EditGoal(() => RaceCfg.GoalBuyLimit = on ? 12 : 0)),
                new(buys, 1, MaxPurchases, n => EditGoal(() => RaceCfg.GoalBuyLimit = n))),
            raisingMode != RaisingMode.Pedigree ? null : new(
                new(Math.Clamp(RaceCfg.PermissionsPerPedigree, 1, 20), 1, 20, n => EditGoal(() => RaceCfg.PermissionsPerPedigree = n)),
                new(RaceCfg.DiscardLeftoverPermissions, on => EditGoal(() => RaceCfg.DiscardLeftoverPermissions = on)),
                new(RaceCfg.DiscardOldFormsWhenDone, on => EditGoal(() => RaceCfg.DiscardOldFormsWhenDone = on))),
            ReadRegistration(), keep, note, finished ? null : blocker ?? (approve is { On: false } ? LessonReminder : null),
            finished || ChocoboRacingSession.IsEnabled ? raceButton : new("Raise", start, canStart ? () => Raise(false) : null, true),
            canStart && feed != null && own?.Rank < ChocoboBreedingPlan.MaxRank ? new("TrainNow", Text("TrainNow"), () => Raise(true)) : null,
            ReadHeredity(goal, false, own, forms), ReadHeredity(goal, true, own, forms),
            quote.Required && quote.Issue == null ? quote.Total : null, approve, reset,
            keep && items.Length > 0 && !finished ? BreedingBill(0, 0, 0, 0, items) : null);
        view.StableDesk(plan);

        // Recompute after an edit, before offering any spending or retirement action.
        if (BreedingRun.IsRunning || plan.Mode != raisingMode || goal != SelectionGoal(raisingMode) || (!pedigree && previewAt == 0)) return;
        if (!keep)
        {
            var step = pedigree ? BreedingRun.UpcomingStep : choice?.AfterRetirement ?? choice?.Step;
            var review = pedigree ? ReviewPedigree(own, forms, step) :
                ReviewGoal(own, forms, goal, choice!, left, permits, blocker, quote, confirmed, saved != null, items);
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
        bool growing = Active && Current?.Promoting == true;
        if (growing) lines.Add("正在提升血统，达到 G9 后再筛选羽色、星级和技能。");
        if (Active && !growing && Target.Ability != 0) lines.Add("目标先天技能　" + RaceChocobo.AbilityName(Target.Ability));
        if (Active && !growing && Target.Learned != 0) lines.Add("目标后天技能　" + RaceChocobo.AbilityName(Target.Learned));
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
                    RaceChocobo.GetForms(), growing ? GoalPlanner.RaisePedigree : Active ? Target : new(0));
            if (Active)
            {
                if (!growing && (Target.Colour != 0 || Target.Ability == 0))
                    lines.Add("目标羽色　" + (Target.Colour == 0 ? Text("Any") : ColourLabel(Target.Colour)));
                if (Current is { Step.Kind: not (BreedingStepKind.Race or BreedingStepKind.Wait) } current)
                    quote = GoalCosts(current, Target, CoversLeft, PurchasesLeft);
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
