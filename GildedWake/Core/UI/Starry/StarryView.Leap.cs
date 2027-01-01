using System;
using System.Linq;
using System.Numerics;
using System.Text.Json;

namespace Saucy;

public partial class PluginUI
{
    // Tier 1 gold, 2 silver, 3 bronze. Collected, checking and pending-route are separate states.
    internal readonly record struct LeapMedal(int Tier, bool Collected, bool Checking, int Order);
    private sealed record Climb(Session Run, string Subtitle, string Clock, string? Status, string? Notice,
        Flag? Auto, Flag? Leave, Flag? Retry, Key? Extra, int Jumps = 0, int Landed = 0, int Errors = 0,
        LeapMedal[]? Medals = null, string? Route = null, bool Active = false, bool Inside = false);

    private sealed partial class StarryView
    {
        private void GaugeRow(Form f, bool medals, int amount, int total)
        {
            if (total > 0) f.Row(46, (p, s) => LeapGauge(p, s.X, medals, amount, total));
        }

        private void LeapGauge(Vector2 start, float width, bool medals, int amount, int total)
        {
            if (total <= 0) return;
            int kind = medals ? ExperienceMeter : TaskMeter;
            string label = medals ? "已拿到" : "当前路线";
            string count = $"{amount} / {total} {(medals ? "枚" : "跳")}";
            float value = 100f * Math.Clamp(amount, 0, total) / total;
            float e = Em, right = width - Measure(count);
            BadgeIcon(start, e * 1.2f, kind, value);
            Label(start + new Vector2(e * 1.5f, e * .1f), Ellipsis(label, Math.Max(0, right - e * 2)), Ink);
            Label(start + new Vector2(Math.Max(0, right), e * .1f), count, MeterInk[MeterTint(kind, value)]);
            Gauge(start + new Vector2(0, e * 1.45f), new(width, 1.25f * e), kind, value);
        }

        private void MedalLine(Vector2 start, float width, ReadOnlySpan<LeapMedal> medals)
        {
            if (medals.Length == 0) return;
            float unit = MathF.Max(1, MathF.Floor(MathF.Min(Em * 1.8f, width / medals.Length) / 11));
            float w = MathF.Min(Em * 2.5f, width / medals.Length);
            for (int i = 0; i < medals.Length; ++i)
            {
                var mark = medals[i];
                uint color = mark.Tier switch { 1 => Gold, 2 => 0xACD6FF, _ => 0xF59660 };
                if (!mark.Collected && mark.Order == 0 && !mark.Checking) color = Line;
                var pos = start + new Vector2(MathF.Floor(i * w + (w - unit * 9) / 2), 0);
                void Dot(int x, int y, int a, int b, uint c) =>
                    Fill(pos + new Vector2(x, y) * unit, new Vector2(a, b) * unit, c);
                Dot(1, 0, 3, 3, mark.Collected ? 0x4DC9C3 : Line);
                Dot(5, 0, 3, 3, mark.Collected ? 0x41A5B3 : Ocean);
                Dot(2, 2, 5, 1, color);
                Dot(1, 3, 7, 5, color);
                Dot(2, 8, 5, 1, color);
                Dot(2, 4, 5, 4, mark.Collected ? color : Night);
                Dot(3, 3, 3, 5, mark.Collected ? color : Night);
                if (mark.Collected)
                {
                    Dot(2, 5, 2, 1, Night);
                    Dot(3, 6, 2, 1, Night);
                    Dot(4, 5, 2, 1, Night);
                    Dot(5, 4, 2, 1, Night);
                    Dot(2, 3, 2, 1, Ink);
                }
                if (mark.Checking || mark.Order == 1 && !mark.Collected)
                    Dot(1, 10, 7, 1, Calm || StageFrame < 14 ? Mint : Ink);
            }
        }

        // Examples come from the same 27 course summaries as the standalone guide.
        // No route planning, game requests or writes happen when changing examples.
        private sealed record ExampleCourse(int id, int jumps, int seconds, int planned);
        private static ExampleCourse[] ReadExamples()
        {
            using var data = typeof(StarryView).Assembly.GetManifestResourceStream("Starry.leap-samples.json")!;
            return JsonSerializer.Deserialize<ExampleCourse[]>(data)!;
        }
        private static readonly Lazy<ExampleCourse[]> Examples = new(ReadExamples);
        private static readonly string[] CourseTitles = Enumerable.Range(0, 27)
            .Select(i => (i < 9 ? "贝拉哈迪亚的陨落" : i < 18 ? "坠落之城尼姆" : "妖精领舞步") + $" · {i % 9 + 1}").ToArray();
        private static readonly string[] Mountains = ["科瑞尔山 · 圆形广场", "巨人柱 · 奇妙广场"];
        private static readonly string[] Scenarios = ["正常登顶", "中途失足一次", "连续失足"];
        private int mapIndex, hill, scenario;

        private void ClimbActions(Form f, Key plan, Key start, Key? extra)
        {
            int count = extra == null ? 2 : 3;
            float gap = Compact ? 9 : 14;
            float before = f.Gap + 20;
            // On a phone the main action spans the first row. The two
            // alternatives stay together in the next one.
            if (extra is { } third && (WindowWidth <= 531 || f.W < 412))
            {
                f.Button(start, before);
                f.Columns(2, 123, (i, c) => c.Row(42, (p, s) =>
                {
                    if (i == 0) DrawKey(plan, p, s);
                    else DrawKey(third, p, s);
                }), gap, gap);
                return;
            }
            float width = (f.W - (count - 1) * gap) / count;
            bool multiline = extra is { } last && Measure(last.Label) / Unit + 28 > width;
            f.Columns(count, 123, (i, c) => c.Row(multiline ? 65 : 46, (p, s) =>
            {
                if (i == 0) DrawKey(plan, p, s);
                else if (i == 1) DrawKey(start, p, s);
                else if (extra is { } key) DrawKey(key, p, s);
            }), gap, before);
        }

        public void ClimbPage(Climb state)
        {
            Session run = state.Run;
            bool leap = run.Item == NavItem.LeapOfFaith;
            bool local = run.Arrival.On && !state.Active;
            bool demo = !state.Inside && !state.Active;
            if (!leap && demo) RescueEast = hill == 1;
            Sheet(run.Item, !leap && demo ? Mountains[hill] : state.Subtitle, f =>
            {
                ArrivalHeader(f, run, leap ? "自动跳跳乐" : "自动营救");
                if (state.Clock.Length > 0) f.Info(state.Inside ? "本场剩余" : "距离下场开放", state.Clock);
                if (state.Status is { Length: > 0 }) f.Text(state.Status, 15, finish.Aqua);
                if (state.Inside)
                {
                    f.Info(leap ? "失误" : "重试", $"{state.Errors} 次");
                    if (state.Medals is { Length: > 0 } medals)
                    {
                        f.Row(32, (p, s) => MedalLine(p, s.X, medals));
                        GaugeRow(f, true, medals.Count(m => m.Collected), medals.Length);
                    }
                    GaugeRow(f, false, state.Landed, state.Jumps);
                    if (state.Route != null) f.Text(state.Route, 14);
                }
                if (!local && state.Auto is { } start) f.Check("ClimbStart", "进场后自动开跑", start, 19);
                if (state.Leave is { } leave) f.Check("ClimbLeave", "到达终点后自动确认并退出", leave, local ? 19 : 4);
                if (!local && state.Retry is { } retry) f.Check("ClimbRetry", "失足后重新报名（最多 3 次）", retry, 19);
                if (!local)
                    f.Text(state.Notice ?? (leap ? "选「只等下一场」会在开放时报名。跳跃时按方向键可接手。" :
                        "选「只等下一场」会在开放时报名。攀登时按方向键可接手。"), 14, before: 19);
                ClimbActions(f, run.Secondary, run.Start, local ? null : state.Extra);
            });
            if (state.Medals is { Length: > 0 } details)
            {
                FormSection(f => f.Foldout("Trophies", "奖牌明细", "", body =>
                {
                    foreach (var medal in details)
                    {
                        var tier = medal.Tier switch { 1 => "金", 2 => "银", _ => "铜" };
                        var report = medal.Collected ? "已拿到" : medal.Checking ? "等待确认" :
                            !state.Active ? "未拿到" : medal.Order > 0 ? $"路线第 {medal.Order} 枚" :
                            state.Jumps == 0 ? "规划中" : "暂时跳过";
                        body.Info(tier + "奖牌", report);
                    }
                }));
            }
            if (demo)
                FormSection(f =>
                {
                    f.Heading(leap ? "关卡预演" : "场地预演", badge: "仅影响离线示例");
                    if (leap)
                    {
                        var sample = Examples.Value[mapIndex];
                        f.Select("Course", "预演关卡", new(CourseTitles[mapIndex], CourseTitles, i => mapIndex = i));
                        f.Columns(2, 210, (i, c) =>
                        {
                            if (i == 0) c.Info("计划拾取", $"{sample.planned} / 10 枚");
                            else c.Info("路线估算", $"{sample.jumps} 跳 · {sample.seconds} 秒");
                        });
                        f.Text("预演使用示例奖牌位置。进场后会识别关卡，按本场奖牌重新规划。", 14);
                    }
                    else
                    {
                        f.Columns(2, 210, (i, c) =>
                        {
                            if (i == 0) c.Select("RescueSite", "场地", new(Mountains[hill], Mountains, value => hill = value));
                            else c.Select("RescueScene", "情况", new(Scenarios[scenario], Scenarios, value => scenario = value));
                        });
                        if (scenario != 0)
                            f.Text(state.Retry is { On: true } && !local ?
                                (scenario == 1 ? "示例 · 失足后重新报名，再次登顶。" : "示例 · 重试三次后交还控制。") :
                                "示例 · 失足后交还控制。", 14);
                    }
                });
            Recent(run.Record);
        }
    }
}
