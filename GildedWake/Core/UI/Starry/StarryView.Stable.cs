// SPDX-License-Identifier: AGPL-3.0-or-later
using Dalamud.Bindings.ImGui;
using System;
using System.Linq;
using System.Numerics;

namespace Saucy;

public partial class PluginUI
{
    // A consent belongs to the displayed quote. It cannot transfer to another
    // character, bird, pair, goal or price, including a click from a stale frame.
    private sealed class RetirementReview
    {
        private string? current;
        public bool Approved { get; private set; }
        public void Reset() { current = null; Approved = false; }
        public Flag Bind(string quote)
        {
            if (current != quote) { current = quote; Approved = false; }
            return new(Approved, value => { if (current == quote) Approved = value; });
        }
    }

    private enum RaisingMode { OnlyRace, Breed, Pedigree }
    private const string LessonReminder = "请先核对技能费用，再勾选先天、后天技能下方的开关。";
    private const string GrowingNote = "G9 前练到 40 级退役配种，达到 G9 后再筛选羽色、星级和技能。";
    private static readonly string[] RaisingNames = ["练当前赛鸟到 50 级", "按羽色和星级选育", "逐代提升血统至 G9"];
    private sealed record TrainingPlan(Flag Enabled, string[] Attributes, Func<int, Flag> Select, string Focus,
        int Remaining, int Price, string? Next);
    private sealed record CoverPlan(Flag Wait, Count Covers, Flag Buy, Count Permits);
    private sealed record PedigreePlan(Count Compare, Flag DiscardExtra, Flag DiscardOld);
    private sealed record StablePlan(RaisingMode Mode, Pick Strategy, TrainingPlan Training, Feathers Colours, Flag Perfect,
        CoverPlan? Cover, PedigreePlan? Pedigree, Registration Tag, bool Keep, string? Note, string? Blocker, Key Start, Key? TrainOnly,
        Heredity? Skill = null, Heredity? Learned = null, StablePrice[]? Lessons = null,
        Flag? ApproveLessons = null, Key? ResetPlan = null);
    private readonly record struct ParentInfo(string Label, string Coat, uint? Tint, Func<string> Details);
    private sealed record PairInfo(ParentInfo Father, ParentInfo Mother, string Stars, string Colour, string Success, string Help, string? Skill = null);
    private sealed record Forecast(PairInfo? Pair, string? Odds, string? Details);
    private sealed record Errand(Flag? Retire, string Description, Key? Action);
    private readonly record struct StablePrice(string Label, int? Gil = null, int? Mgp = null, string? Note = null);
    private static StablePrice LessonPrice(string label, int total, int books, int bottles, bool leveling = false)
    {
        string items = (books, bottles) switch
        {
            (0, 0) => "背包道具够用",
            (0, _) => $"买 {bottles} 瓶遗忘水",
            (_, 0) => $"买 {books} 本教材",
            _ => $"买 {books} 本教材、{bottles} 瓶遗忘水"
        };
        return new(label, Mgp: total, Note: (leveling ? "每代最多一次" : "本轮最多一次") + $" · {items}");
    }
    private sealed record Estimate(Forecast? Forecast, string[] Advice, StablePrice[] Costs, string? Blocker, string? Consent,
        Flag? Approve, Key Start, Errand? Single);
    private sealed record Certificate(string Label, string? Coat, uint? Colour, string Status, string Sire, string Dam, string Ability, bool Selected);
    private sealed record Documents(int Total, Func<Certificate[]> List, Action? Discard, string? Warning);
    private sealed record StableProgress(string Heading, bool Leveling, string Status, string[] Notes, StablePrice[] Costs, Forecast? Forecast,
        int Spent, int Budget, Key Stop);

    private sealed partial class StarryView
    {
        private void TrainingPrefs(Form f, TrainingPlan plan)
        {
            f.Foldout("TrainingPrefs", "训练偏好", plan.Focus, body =>
            {
                const float height = 42;
                float gap = Compact ? 6 : 12, x = 0, y = 0;
                var buttons = new (Vector2 Offset, float Width)[plan.Attributes.Length];
                for (int i = 0; i < buttons.Length; i++)
                {
                    float width = MathF.Min(body.W, Measure(plan.Attributes[i]) / Unit + 28);
                    if (x > 0 && x + width > body.W)
                    {
                        x = 0;
                        y += height + gap;
                    }
                    buttons[i] = (new Vector2(x, y), width);
                    x += width + gap;
                }
                body.Row(y + height, (p, _) =>
                {
                    for (int i = 0; i < buttons.Length; ++i)
                    {
                        var flag = plan.Select(i);
                        var (offset, width) = buttons[i];
                        ChoiceTile("TrainStat" + i, plan.Attributes[i], flag.On, () => flag.Set?.Invoke(!flag.On),
                            p + offset * Unit, new Vector2(width, height) * Unit);
                    }
                });
                body.Text("优先补所选属性中最低的一项。全部取消时均衡训练五项。", 14);
                if (plan.Next is { } next) body.Text(next, 15, finish.Aqua);
            });
            if (plan.Price > 0)
            {
                string summary = $"预计还可训练 {plan.Remaining} 次 · 饲料最多";
                string estimate = $"{plan.Remaining * plan.Price:N0} 金碟币";
                string price = $"按每份上限 {plan.Price:N0} 金碟币估算";
                float prefix = FaceWidth(summary, 14 / 16f) / Unit;
                float width = prefix + 36 + Measure(estimate) / Unit;
                bool split = width > f.W;
                bool wrap = width + 12 + FaceWidth(price, 14 / 16f) / Unit > f.W;
                if (split) f.Text(summary, 14);
                f.Row(26, (p, s) =>
                {
                    if (!split) LineText(p, s, summary, finish.Sub, 14, shadow: false);
                    var at = p + new Vector2((split ? 0 : prefix + 12) * Unit, 0);
                    Art("mgp", at + new Vector2(0, 3 * Unit), new(20 * Unit));
                    at.X += 24 * Unit;
                    LineText(at, new(p.X + s.X - at.X, s.Y), estimate, finish.Sun, 16);
                    if (!wrap)
                    {
                        var offset = new Vector2((width + 12) * Unit, 0);
                        LineText(p + offset, s - offset, price, finish.Sub, 14, shadow: false);
                    }
                }, split ? 4 : null);
                if (wrap) f.Text(price, 14, before: Compact ? 6 : f.Gap);
            }
        }

        private void BreedingOptions(Form f, StablePlan plan)
        {
            if (plan.Cover is { } cover && plan.Mode == RaisingMode.Breed)
            {
                string what = $"最多 {cover.Covers.Value} 胎 · " + (cover.Buy.On ? $"可补 {cover.Permits.Value} 张" : "只用背包证书");
                f.Foldout("CoverLimits", "配种与补证", what, body =>
                {
                    body.Columns(2, 210, (i, c) =>
                    {
                        if (i == 0) c.Number("Covers", "配种次数", cover.Covers, true);
                        else c.Check("BuyForms", "缺少配对时自动补证", cover.Buy, height: 41);
                    }, end: true);
                    if (cover.Buy.On) body.Number("Permits", "最多补证", cover.Permits);
                    NameFields(body, plan.Tag);
                    if (plan.Training.Enabled.On) TrainingPrefs(body, plan.Training);
                });
            }
            if (plan.Pedigree is { } successive)
                f.Foldout("PedigreeOptions", "逐代配种设置", "证书与命名", body =>
                {
                    body.NumericField("CompareForms", "每代比较证书数", successive.Compare);
                    body.Check("DiscardExtra", "用完本代后丢弃多余的配种许可", successive.DiscardExtra);
                    body.Check("DiscardOld", "达标后清理旧证书", successive.DiscardOld);
                    NameFields(body, plan.Tag);
                    if (plan.Keep) body.Text("当前已是 G9，本轮不会配种、退役或丢证。", 14);
                    else if (plan.Training.Enabled.On) TrainingPrefs(body, plan.Training);
                });
        }

        public void StableDesk(StablePlan plan)
        {
            Sheet(NavItem.ChocoboBreeding, plan.Keep ? "训练与练级" : "配对与巡回", f =>
            {
                f.Heading("培养目标");
                f.Select("Mode", "培养方式", plan.Strategy);
                if (plan.Mode == RaisingMode.Breed)
                {
                    f.Columns(2, 210, (i, c) =>
                    {
                        if (i == 0) c.LinkField("Feather", "目标羽色", plan.Colours.Name, OpenColours, true, plan.Colours.Tint);
                        else c.Check("PerfectBird", "要求五项全 4 星", plan.Perfect, height: 41);
                    }, end: true);
                    if (plan.Skill is { } skill && plan.Learned is { } learned)
                        f.Columns(2, 210, (i, c) =>
                        {
                            if (i == 0) c.LinkField("Hereditary", "先天技能", skill.Name, () => OpenHeredity(false), true);
                            else c.LinkField("Learned", "后天技能", learned.Name, () => OpenHeredity(true), true);
                        });
                    if (plan.Lessons is { Length: > 0 } prices)
                    {
                        int cap = prices.Sum(p => p.Mgp ?? 0);
                        if (plan.ApproveLessons is { } approve)
                            f.Check("ApproveLessons", cap > 0 ? "自动购换技能并购买缺少道具" : "自动更换后天技能（仅用背包道具）", approve);
                        f.Text(cap > 0
                            ? $"只换后天技能。优先用背包里的教材和遗忘水，最多花 {cap:N0} 金碟币。"
                            : "只换后天技能。背包里的教材和遗忘水已够用，无需购买。", 14, finish.Sub, before: 4);
                        foreach (var cost in prices) StableCost(f, cost);
                    }
                }
                if (plan.Note is { } note) f.Text(note, 16, finish.Aqua);
                var training = plan.Training;
                f.Columns(plan.Keep ? 1 : 2, 214, (i, c) =>
                {
                    if (i == 0) c.Check("AutoTrain", plan.Keep ? "自动训练（3 级饲料）" : "达标后自动训练", training.Enabled);
                    else if (plan.Cover is { } cover) c.Check("WaitAtGate", "等雏鸟时参加机遇任务", cover.Wait);
                });
                if (plan.Keep && training.Enabled.On) TrainingPrefs(f, training);
                BreedingOptions(f, plan);
                if (plan.Mode == RaisingMode.Breed && plan.ResetPlan is { } reset) f.Actions(reset);
                if (!plan.Keep) return;
                if (plan.Blocker is { } warning) f.Text(warning, 15, finish.Sun, note: true);
                if (plan.TrainOnly is { } once) f.Actions(once, plan.Start);
                else f.Actions(plan.Start);
            });
            if (plan.Mode == RaisingMode.Breed) FeatherDialog(plan.Colours);
            if (plan.Mode == RaisingMode.Breed && (selectLearned ? plan.Learned : plan.Skill) is { } selection)
                HeredityDialog(selection);
            NameDialog(plan.Tag);
        }

        public void StableNotice(string text, bool race = false)
        {
            Sheet(NavItem.ChocoboBreeding, "训练与练级", f =>
            {
                f.Heading("培养目标");
                f.Text(text, 16, note: true);
                if (race) f.Actions(Go("ToRace", "查看比赛", NavItem.ChocoboRacing) with { Primary = true });
            });
        }

        public void StableStatus(StableProgress state)
        {
            Sheet(NavItem.ChocoboBreeding, state.Leveling ? "训练与练级" : "配对与巡回", f =>
            {
                f.Heading(state.Heading, badge: state.Leveling ? "目标 50 级" : null);
                f.Text(state.Status, 16, finish.Aqua);
                foreach (var note in state.Notes) f.Text(note);
                if (state.Budget > 0)
                {
                    f.Info("饲料支出", $"{state.Spent:N0} / {state.Budget:N0} 金碟币");
                    f.Row(19, (p, s) => Gauge(p, s, ExperienceMeter, Math.Clamp(100f * state.Spent / state.Budget, 0, 100)), 6);
                }
                foreach (var cost in state.Costs) StableCost(f, cost);
                if (state.Leveling) f.Actions(Go("ToRace", "查看比赛", NavItem.ChocoboRacing), state.Stop);
                else f.Actions(state.Stop);
            });
            if (state.Forecast != null) FormSection(f => Odds(f, state.Forecast));
        }

        private void Odds(Form f, Forecast value)
        {
            if (value.Pair is { } pair)
            {
                f.Columns(2, 282, (i, c) =>
                {
                    var parent = i == 0 ? pair.Father : pair.Mother;
                    bool stack = Measure(parent.Label + parent.Coat) > (c.W - 59) * Unit;
                    c.Row(stack ? 68 : 44, (p, s) =>
                    {
                        float u = Unit;
                        Solid(p, s, finish.Low);
                        Border(p, s, u, finish.Thin);
                        if (ImGui.IsMouseHoveringRect(p, p + s)) ImGui.SetTooltip(parent.Details());
                        var line = new Vector2(s.X - 28 * u, stack ? s.Y * .5f : s.Y);
                        p.X += 14 * u;
                        LineText(p, line, parent.Label, finish.Sub, 16, shadow: false);
                        if (stack) p.Y += line.Y;
                        float x = stack ? 0 : Math.Max(0, line.X - Measure(parent.Coat) - 25 * u);
                        if (parent.Tint is { } color)
                        {
                            var chip = p + new Vector2(x, line.Y / 2 - 9 * u);
                            Solid(chip, new(18 * u), color);
                            Border(chip, new(18 * u), u, finish.Rail);
                            x += 25 * u;
                        }
                        LineText(p + new Vector2(x, 0), new(line.X - x, line.Y), parent.Coat, finish.Aqua, 16, stack ? 0 : 1);
                    });
                });
                int count = pair.Skill == null ? 3 : 4;
                f.Columns(count, 96, (i, c) =>
                {
                    var (label, amount) = i switch
                    {
                        0 => ("登记全 4 星", pair.Stars),
                        1 => ("命中羽色", pair.Colour),
                        2 when pair.Skill != null => ("命中技能", pair.Skill),
                        _ => ("本胎达标", pair.Success)
                    };
                    Stat(c, label, amount, pair.Help);
                }, max: count == 4 ? f.W < 420 ? 2 : 4 : f.W < 312 ? 1 : 3);
            }
            else if (value.Odds != null) f.Info("全 4 星预估", value.Odds);
            if (value.Details != null) f.Text(value.Details, 14);
        }

        private void StableCost(Form f, StablePrice price)
        {
            if (price.Gil == null && price.Mgp == null)
            {
                f.Text(price.Label, 15, finish.Sun);
                return;
            }

            float u = Unit;
            string gil = price.Gil?.ToString("N0") ?? "";
            string mgp = price.Mgp?.ToString("N0") ?? "";
            float Span(string amount, string name) => amount.Length == 0 ? 0 :
                28 + (Measure(amount) + Measure(name)) / u + 8;
            float gold = Span(gil, "金币"), tokens = Span(mgp, "金碟币");
            float gap = gold > 0 && tokens > 0 ? 14 : 0;
            float sums = gold + gap + tokens;
            float prefix = Measure(price.Label) / u + 14;
            bool labelAbove = prefix + sums > f.W, twoLines = sums > f.W;
            bool inlineNote = price.Note != null && !labelAbove &&
                prefix + sums + 16 + FaceWidth(price.Note, 14 / 16f) / u <= f.W;
            if (labelAbove) f.Text(price.Label, 16);
            f.Row(twoLines ? 57 : 26, (p, s) =>
            {
                if (!labelAbove) LineText(p, new(prefix * u, s.Y), price.Label, finish.Sub, 16, shadow: false);
                var at = p + new Vector2(labelAbove ? 0 : prefix * u, 0);
                void Amount(string icon, string value, string unit, uint ink)
                {
                    Art(icon, at + new Vector2(0, 2 * u), new(22 * u));
                    at.X += 27 * u;
                    float w = Measure(value) + 2 * u;
                    LineText(at, new(w, 26 * u), value, ink, 16);
                    at.X += w + 6 * u;
                    LineText(at, new(Measure(unit) + 3 * u, 26 * u), unit, Ink, 16);
                }
                if (gold > 0) Amount("gil", gil, "金币", 0xFF9588u);
                if (tokens > 0)
                {
                    at = p + (twoLines ? new Vector2(0, 31) : new Vector2((labelAbove ? 0 : prefix) + gold + gap, 0)) * u;
                    Amount("mgp", mgp, "金碟币", finish.Sun);
                }
                if (inlineNote) LineText(p, s, price.Note!, finish.Sub, 14, 1, false);
            }, labelAbove ? 4 : null);
            if (!inlineNote && price.Note != null) f.Text(price.Note, 14, before: 4);
        }

        private void OneStep(Form f, Errand? single)
        {
            if (single == null) return;
            f.Foldout("SingleStep", "只执行下一步", "", body =>
            {
                if (single.Retire is { } retire) body.Check("AutoRetire", "自动回答退役确认问题", retire);
                body.Text(single.Description, 15);
                if (single.Action is { } button) body.Button(button);
            });
        }

        public void ReviewPair(Estimate plan, Documents? docs)
        {
            FormSection(f =>
            {
                f.Heading("下一胎预估", docs == null ? null : ViewForms(docs.Total, true));
                if (plan.Forecast is { } forecast) Odds(f, forecast);
                foreach (var cost in plan.Costs) StableCost(f, cost);
                foreach (var line in plan.Advice) f.Text(line, 15);
                if (plan.Blocker is { } blocker) f.Text(blocker, 15, finish.Sun, note: true);
                if (plan.Approve is { } flag) f.Check("ApproveRetire", "确认允许退役并更换当前赛鸟（无法撤销）", flag);
                f.Actions(Go("OpenTour", "巡回安排", NavItem.GateRunner), plan.Start, plan.Approve == null ? null : 16);
                if (plan.Consent is { } warning) f.Text(warning, 14);
                OneStep(f, plan.Single);
            });
            if (docs != null) CertificatesDialog(docs);
        }

        private Key ViewForms(int count, bool brief) => new("SeeForms", brief ? $"背包证书 × {count}" : $"查看 {count} 张", () => Present("Forms"));

        public void DocumentsPage(Documents docs)
        {
            FormSection(f =>
            {
                f.Heading("背包证书", ViewForms(docs.Total, false));
                f.Text("查看证书及双亲星级。选育时自动挑选合适的双亲。", 14);
            });
            CertificatesDialog(docs);
        }

        private void CertificateCard(Form tile, Certificate cert)
        {
            var u = Unit;
            float width = tile.W - 24;
            bool hasDye = !string.IsNullOrEmpty(cert.Coat);
            float dyeWidth = hasDye ? FaceWidth(cert.Coat!, 1) / u + 30 : 0;
            bool twoRows = hasDye && FaceWidth(cert.Label, 1) / u + dyeWidth + 14 > width;
            var names = Wrap(cert.Label, width, 16);
            float top = names.Length * 25 + (twoRows ? 28 : 0);
            var genes = new[] { cert.Sire, cert.Dam }.Where(t => t.Length > 0).ToArray();
            var lines = genes.SelectMany(t => Wrap(t, width, 14)).ToArray();
            bool fit = lines.Length > 0 && FaceWidth(lines[0] + cert.Status, 14f / 16) <= (width - 10) * u;
            var notes = fit || cert.Status.Length == 0 ? Array.Empty<string>() : Wrap(cert.Status, width, 14);
            float mark = cert.Selected ? 37 : 0;
            float h = top + mark + 23 + 28 * (lines.Length + notes.Length);
            tile.Row(h, (p, s) =>
            {
                Solid(p, s, cert.Selected ? finish.Card : finish.Base);
                Border(p, s, 2 * u, cert.Selected ? finish.Aqua : finish.Rail);
                if (cert.Ability.Length > 0 && ImGui.IsMouseHoveringRect(p, p + s)) ImGui.SetTooltip(cert.Ability);
                p += new Vector2(12, 12) * u;
                WriteLines(p, new(width * u, names.Length * 25 * u), names, 16, 25, Ink);
                if (hasDye)
                {
                    var dye = p + new Vector2(twoRows ? 0 : Math.Max(width * .43f, FaceWidth(cert.Label, 1) / u + 14), twoRows ? top - 26 : 0) * u;
                    if (cert.Colour is { } tint)
                    {
                        Solid(dye + new Vector2(0, 3 * u), new(19 * u), tint);
                        Border(dye + new Vector2(0, 3 * u), new(19 * u), u, finish.Sub);
                    }
                    LineText(dye + new Vector2(30 * u, 0), new(p.X + width * u - dye.X - 30 * u, 25 * u), cert.Coat!, Ink);
                }
                p.Y += top * u;
                if (cert.Selected) LineText(p, new(width * u, mark * u), "本次推荐", finish.Aqua);
                p.Y += (mark + 3) * u;
                WriteLines(p, new(width * u, lines.Length * 28 * u), lines, 14, 28, finish.Sub);
                if (fit) LineText(p, new(width * u, 28 * u), cert.Status, finish.Sub, 14, 1, false);
                else if (notes.Length > 0)
                    WriteLines(p + new Vector2(0, lines.Length * 28 * u), new(width * u, notes.Length * 28 * u), notes, 14, 28, finish.Sub);
            });
        }

        private void CertificatesDialog(Documents docs)
        {
            if (activeDialog != "Forms" && pendingDialog != "Forms") return;
            var certs = docs.List();
            Dialog("Forms", "背包证书", f =>
            {
                if (certs.Length == 0) f.Text("当前背包中没有证书。", note: true);
                else
                {
                    f.Text($"{certs.Length} 张证书。依次列出最高速度、加速力、体力、持久力、适应力。", 16);
                    f.Columns(certs.Length, 260, (i, c) => CertificateCard(c, certs[i]), max: 2);
                }
                if (docs.Discard is { } discard)
                {
                    f.Text(docs.Warning ?? "按住 Ctrl 并点击才能丢弃旧证书。", 14, finish.Sun);
                    f.Button(new("DiscardForms", "按住 Ctrl 丢弃旧证书", ImGui.GetIO().KeyCtrl ? () => { discard(); Dismiss(); } : null, Stop: true));
                }
            }, 660, new("BackToStable", "返回培养", Dismiss, true));
        }
    }
}
