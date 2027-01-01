using Dalamud.Bindings.ImGui;
using System;
using System.Linq;
using System.Numerics;

namespace Saucy;

public partial class PluginUI
{
    private sealed record RacePlan(Pick Course, string Goal, Pick Type, Count? Count,
        string? Explanation, string? Blocked, string? Notice, Action Start);
    private readonly record struct RaceChoice(string Label, Flag Allowed, int Group = 0);
    private sealed record RaceTuning(Flag Avoid, Flag Adaptive, Count Pace, Flag Lanes, Count Left, Count Right,
        Flag Use, Pick? Sprint, Func<RaceChoice[]> Skills, Func<RaceChoice[]> Items, int Allowed, int Total,
        Count Delay, Pick Ping, Flag Learn, Flag Logs, Flag? Debug, string? History, Action Reset);
    private readonly record struct RaceStatus(string Title, string Summary, string Goal, string? Warning, Key Owner,
        int? Place, float Stamina);

    private sealed partial class StarryView
    {
        public void RaceDesk(RacePlan plan)
        {
            Sheet(NavItem.ChocoboRacing, Race.Title, f =>
            {
                f.Heading("本次比赛");
                f.Select("Track", "赛道", plan.Course);
                f.LinkField("RaceGoal", "比赛目标", plan.Goal, () => Present("Goal"));
                if (plan.Notice != null) f.Text(plan.Notice, note: true);
                if (plan.Blocked != null) f.Text(plan.Blocked, color: finish.Sun);
                f.Actions(new("RaceSettings", "比赛设置", () => Present("Prefs")),
                    plan.Blocked == null ? new Key("StartRaces", "开始比赛", plan.Start, true)
                        : new Key("OpenRaising", "前往培养", () => nav.Requested = NavItem.ChocoboBreeding, true));
            });
            Dialog("Goal", "比赛目标", f =>
            {
                if (plan.Count is { } count)
                    f.Columns(2, 230, (i, column) =>
                    {
                        if (i == 0) column.Select("RaceGoalType", "比赛目标", plan.Type, true);
                        else column.Number("RaceCount", "目标场数", count, true);
                    });
                else f.Select("RaceGoalType", "比赛目标", plan.Type);
                if (plan.Explanation != null) f.Text(plan.Explanation, note: true);
            });
        }

        public void RunningRace(RaceStatus status)
        {
            RaceScene();
            FormSection(f =>
            {
                f.Heading(status.Title);
                f.Text(status.Summary, 16);
                f.Info("比赛目标", status.Goal);
                if (status.Place is { } place)
                    f.Row(110, (p, _) =>
                    {
                        ImGui.SetCursorScreenPos(p);
                        LiveMeters(place, Race.Percent, status.Stamina);
                    });
                if (!string.IsNullOrEmpty(status.Warning)) f.Text(status.Warning, color: finish.Sun, note: true);
                f.Actions(new("RaceSettings", "比赛设置", () => Present("Prefs")), status.Owner);
            });
        }

        private bool clearLearning;
        public void RaceOptionsPage(Func<RaceTuning> load)
        {
            if (pendingDialog != "Prefs" && activeDialog != "Prefs") return;
            if (pendingDialog == "Prefs") clearLearning = false;
            var state = load();
            Dialog("Prefs", "比赛设置", f =>
            {
                string pace = state.Adaptive.On ? "动态体力" : $"{state.Pace.Value}% 后加速";
                f.Foldout("Prefs.Path", "选路与体力", (state.Avoid.On ? "提前避障" : "基础选路") + " · " + pace, line =>
                {
                    line.Columns(2, 220, (i, option) =>
                    {
                        if (i == 0) option.Check("Predict", "提前绕开怪物和陷阱", state.Avoid);
                        else option.Check("Dynamic", "根据体力调整加速", state.Adaptive);
                    });
                    if (!state.Adaptive.On) line.Number("Pace", "加速起点（%）", state.Pace);
                    line.Check("UseLanes", "优先使用指定车道", state.Lanes);
                    if (state.Lanes.On) line.Columns(2, 214, (i, option) =>
                    {
                        if (i == 0) option.Number("LaneStart", "最左车道", state.Left, true);
                        else option.Number("LaneEnd", "最右车道", state.Right, true);
                    });
                });
                f.Foldout("Prefs.Skills", "主动技能", !state.Use.On ? "手动使用" :
                    state.Sprint is { } sprint ? "超级冲刺 · " + sprint.Current : "自动使用", line =>
                {
                    line.Check("UseSkills", "自动使用主动技能", state.Use);
                    if (!state.Use.On) return;
                    if (state.Sprint is { } option) line.Select("Sprint", "超级冲刺", option);
                    var skills = state.Skills();
                    line.Columns(skills.Length, 135, (i, cell) =>
                        cell.Check("Skill" + i, skills[i].Label, skills[i].Allowed, small: true), 9, max: 4);
                });
                f.Foldout("Prefs.Items", "赛道道具", $"{state.Allowed} / {state.Total}", line =>
                {
                    string[] names = ["自身强化", "干扰对手", "稀有道具"];
                    var items = state.Items();
                    foreach (var group in items.GroupBy(it => it.Group))
                    {
                        var list = group.ToArray();
                        line.Text(names[group.Key], 14, before: 13);
                        line.Columns(4, 132, (i, cell) =>
                        {
                            if (i < list.Length)
                                cell.Check($"Item{group.Key}.{i}", list[i].Label, list[i].Allowed, small: true);
                        }, 8, 6);
                    }
                });
                f.Foldout("Prefs.More", "更多设置", $"场间等待 {state.Delay.Value} 秒", line =>
                {
                    line.Number("RaceDelay", "赛后等待（秒）", state.Delay);
                    line.Select("JumpPing", "起跳校正", state.Ping);
                    line.Check("RaceLearn", "根据实跑记录调整赛道选择", state.Learn);
                    line.Check("RaceLogs", "记录比赛诊断日志", state.Logs);
                    if (state.Debug is { } overlay) line.Check("RaceOverlay", "显示选路辅助线", overlay);
                    if (state.History == null) return;
                    line.Info("已学习", state.History);
                    if (!clearLearning)
                        line.Button(new("ClearLearn", "清空学习记录", () => clearLearning = true));
                    else
                    {
                        line.Text("清空后无法恢复已学习的赛道记录。", color: finish.Sun, note: true);
                        line.Actions(new("CancelClear", "取消", () => clearLearning = false),
                            new("ConfirmClear", "确认清空", () => { clearLearning = false; state.Reset(); }, Stop: true), 12);
                    }
                });
                f.Text("比赛设置会自动保存。手动操作时会暂停自动驾驶。", 14, before: 2);
            }, 710);
        }

        private void PassportDialog(RacePassport profile)
        {
            var bird = profile.Bird;
            Dialog("Attributes", "赛鸟属性", f =>
            {
                (string, string)[] cells =
                [
                    ("羽色",bird.Coat), ("血统",$"G{profile.Pedigree}"),
                    ("评分",profile.Rating.ToString()), ("常规分组",bird.Division)
                ];
                f.Columns(4, 211, (i, col) => col.Info(cells[i].Item1, cells[i].Item2), max: 2);
                f.Row(46, (p, s) =>
                {
                    LineText(p, new(s.X * .5f, 20 * Unit), $"等级经验　Lv.{profile.Rank}", Ink, 15);
                    LineText(p + new Vector2(s.X * .5f, 0), new(s.X * .5f, 20 * Unit), bird.Experience, finish.Sun, 15, 1);
                    Gauge(p + new Vector2(0, 26 * Unit), new(s.X, 20 * Unit), ExperienceMeter, bird.Done * 100);
                });
                float pitch = StatHeight(f.W) + 11;
                f.Row(Math.Max(0, pitch * profile.Stats.Length - 11), (p, s) =>
                {
                    for (int i = 0; i < profile.Stats.Length; i++)
                        Attribute(i, profile.Stats[i], p + new Vector2(0, pitch * Unit * i), s.X);
                });
                f.Info("可用训练", bird.Training);
                f.Info("技能", profile.Skills);
            }, withButtons: false);
        }
    }
}
