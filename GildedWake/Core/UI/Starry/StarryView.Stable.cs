using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Saucy;

public partial class PluginUI
{
    private enum RaisingMode { Breed, OnlyRace, Pedigree }
    private enum StableAction { None, Perfect, Train, Wait, Start, TrainOnly, Race }
    private sealed record StablePlan(RaisingMode Mode, string Feather, uint? Colour, bool Perfect,
        bool Keep, bool Train, bool Wait, string Training, string Budget, string Limits, string Note,
        string? Blocker, string Start, bool Finished, bool CanTrainOnce, bool CanTrain = true);

    private readonly record struct ParentInfo(string Label, string Coat, uint? Tint, Func<string> Details);
    private sealed record PairInfo(ParentInfo Father, ParentInfo Mother, string Stars, string Colour, string Success, string Help);

    private static string ModeLabel(RaisingMode mode) => mode switch
    {
        RaisingMode.OnlyRace => "练当前赛鸟到 50 级",
        RaisingMode.Pedigree => "逐代提升血统至 G9",
        _ => "按羽色和星级选育"
    };

    private sealed partial class StarryView
    {
        private bool trainingOpen, coversOpen;

        private void FeatherField(Vector2 at, float w, StablePlan plan, Action options)
        {
            float u = Unit;
            var size = new Vector2(w, 41 * u);
            Print(at + new Vector2(0, 3 * u), "目标羽色", finish.Sub, relief:false);
            at.Y += 28 * u;
            if (Hit("GoalColour", at, size, out bool over)) ImGui.OpenPopup("###StableCoat");
            Tile(at, size, over);
            var chip = at + new Vector2(14, 11) * u;
            if (plan.Colour is { } tint) Solid(chip, new(19 * u), tint);
            Border(chip, new(19 * u), u, finish.Rim);
            Print(at + new Vector2(42, 13) * u, Ellipsis(plan.Feather, w - 72 * u), over ? finish.Aqua : Ink);
            Print(at + new Vector2(w - 24 * u, 13 * u), "›", finish.Aqua);
            ImGui.SetNextWindowSizeConstraints(new(MathF.Min(270 * u, w), 0), new(MathF.Max(320 * u, w), 380 * u));
            if (!ImGui.BeginPopup("###StableCoat")) return;
            try
            {
                options();
                if (ImGui.IsKeyPressed(ImGuiKey.Escape)) ImGui.CloseCurrentPopup();
            }
            finally { ImGui.EndPopup(); }
        }

        private bool StableFold(string id, string title, string summary, bool open, Vector2 at, float w)
        {
            var click = Fold(id, title, open, at, w);
            float scale = 14f / 16;
            string detail = Ellipsis(summary, (w - Measure(title) - 68 * Unit) / scale);
            Print(at + new Vector2(w - FaceWidth(detail, scale) - 14 * Unit, 14 * Unit), detail, finish.Sub, scale);
            return click;
        }

        // The evening layout keeps the goal and its action next to the scene. The
        // passport, forecast and certificates live in the outer page's scroll flow.
        public StableAction StableDesk(StablePlan plan, Action modes, Action colours, Action training, Action limits)
        {
            bool target = plan.Mode == RaisingMode.Breed;
            bool pair = target && !plan.Keep;
            bool slim = Width < 520 * Unit;
            bool showTraining = plan.Train && plan.CanTrain;
            float y = pair ? 107 : 102;
            float colourY = y;
            if (target) y += slim ? 125 : 83;
            float noteY = y;
            if (plan.Note.Length != 0) y += 38;
            float checksY = y;
            if (plan.CanTrain || !plan.Keep) y += !plan.Keep && slim && plan.CanTrain ? 74 : 32;
            float trainingY = y + 14;
            bool trainExpanded = showTraining && trainingOpen;
            if (showTraining) y += 56 + (trainExpanded ? 62 : 0) + (plan.Budget.Length != 0 ? 38 : 0);
            float coversY = y + 14;
            bool coversExpanded = pair && coversOpen;
            if (pair) y += 56 + (coversExpanded ? slim ? 279 : 222 : 0);
            float warningY = y + 12;
            if (plan.Keep && !string.IsNullOrEmpty(plan.Blocker)) y += 40;
            if (plan.Keep) y += 80; // action margin and 46px key
            if (plan.CanTrainOnce && slim) y += 56;
            float height = MathF.Max(324, y + (pair ? 46 : 42));
            StableAction action = StableAction.None;
            BesideScene(NavItem.ChocoboBreeding, () =>
            {
                float w = Width, u = Unit;
                var origin = Cursor + new Vector2(0, MathF.Max(0, (height - y - (pair ? 46 : 42)) * .5f) * u);
                Vector2 Point(float x, float row) => origin + new Vector2(x, row) * u;
                Caption(Point(0, pair ? 12 : 7), "培养目标", w);
                Field("StableMode", "培养方式", ModeLabel(plan.Mode), Point(0, pair ? 51 : 46), w, true, modes);
                if (target)
                {
                    float half = slim ? w : (w - 12 * u) / 2;
                    FeatherField(Point(0, colourY), half, plan, colours);
                    var check = Point(0, colourY + (slim ? 76 : 28));
                    if (!slim) check.X += half + 12 * u;
                    if (Tick("PerfectBird", "要求五项全 4 星", plan.Perfect, check, new(half, 41 * u)))
                        action = StableAction.Perfect;
                }
                void LineAt(float row, string text, uint color, float scale = 1)
                {
                    var p = Point(0, row + 4);
                    string shortText = Ellipsis(text, w / scale);
                    Print(p, shortText, color, scale, false);
                    if (shortText != text && ImGui.IsMouseHoveringRect(p, p + new Vector2(w, Em)))
                        ImGui.SetTooltip(text);
                }
                if (plan.Note.Length != 0) LineAt(noteY, plan.Note, finish.Aqua);
                float trainWidth = !plan.Keep && !slim ? Math.Min(154 * u, w * .45f) : w;
                if (plan.CanTrain && Tick("AutoTrain", plan.Keep ? "自动训练（3 级饲料）" : "达标后自动训练",
                        plan.Train, Point(0, checksY), new(trainWidth, 32 * u)))
                    action = StableAction.Train;
                if (!plan.Keep)
                {
                    float x = slim || !plan.CanTrain ? 0 : trainWidth + 12 * u;
                    var waitAt = Point(0, checksY + (slim && plan.CanTrain ? 42 : 0)) + new Vector2(x, 0);
                    if (Tick("WaitAtGate", "等雏鸟时参加机遇任务", plan.Wait, waitAt, new(w - x, 32 * u)))
                        action = StableAction.Wait;
                }
                if (showTraining)
                {
                    if (StableFold("TrainingPrefs", "训练偏好", plan.Training, trainingOpen, Point(0, trainingY), w))
                        trainingOpen = !trainingOpen;
                    if (trainExpanded)
                    {
                        ImGui.SetCursorScreenPos(Point(0, trainingY + 52));
                        training();
                    }
                    if (plan.Budget.Length != 0)
                        LineAt(trainingY + (trainExpanded ? 118 : 56), plan.Budget, finish.Sub, 14f / 16);
                }
                if (pair)
                {
                    if (StableFold("CoverLimits", "配种与补证", plan.Limits, coversOpen, Point(0, coversY), w))
                        coversOpen = !coversOpen;
                    if (coversExpanded)
                    {
                        ImGui.SetCursorScreenPos(Point(0, coversY + 52));
                        limits();
                    }
                }
                if (!plan.Keep) return;
                if (!string.IsNullOrEmpty(plan.Blocker)) LineAt(warningY, plan.Blocker, 0xFFAB95, 15f / 16);
                var at = Point(0, y - 46);
                float halfKey = plan.CanTrainOnce && !slim ? (w - 12 * u) * .5f : w;
                var key = new Vector2(halfKey, 46 * u);
                if (plan.Finished)
                {
                    // The web mock's "start" would be a dead action for a maxed-out bird.
                    if (GoldKey("StableRace", "前往比赛", at, key, false)) action = StableAction.Race;
                }
                else if (plan.Blocker != null)
                {
                    Tile(at, new(w, key.Y), false);
                    Center(at, new(w, key.Y), "暂不可开始", finish.Sub);
                }
                else
                {
                    if (plan.CanTrainOnce)
                    {
                        var first = slim ? at - new Vector2(0, 56 * u) : at;
                        if (FlatKey("TrainOnce", "仅训练", first, key)) action = StableAction.TrainOnly;
                        if (!slim) at.X += halfKey + 12 * u;
                    }
                    if (GoldKey("StartStable", plan.Start, at, key, false)) action = StableAction.Start;
                }
            }, height, plan.Keep ? "训练与练级" : "配对与巡回");
            return action;
        }

        public void Certificates(int count, Action contents)
        {
            Section("StableForms", 112, () =>
            {
                float u = Unit, w = Width;
                var pos = Cursor;
                Caption(pos + new Vector2(0, 7 * u), "背包证书", w);
                FormLink(pos, w, count, contents, false);
                Print(pos + new Vector2(0, 47 * u), Ellipsis("选育时自动挑选合适的双亲。", w), finish.Sub, 14f / 16, false);
            });
        }

        private void FormLink(Vector2 pos, float w, int count, Action contents, bool inline)
        {
            float u = Unit;
            float width = Math.Min(w, (inline ? 172 : 122) * u);
            string text = inline ? $"背包证书 × {count}  ›" : $"查看 {count} 张  ›";
            if (TextLink("SeeForms", text, pos + new Vector2(w - width, 0), new(width, 32 * u)))
                ImGui.OpenPopup("###GuideForms");
            ImGui.SetNextWindowSizeConstraints(new(Math.Min(330 * u, w), 0), new(Math.Max(380 * u, w * .8f), 450 * u));
            if (!ImGui.BeginPopup("###GuideForms")) return;
            try
            {
                contents();
                if (ImGui.Button("关闭###CloseStableForms") || ImGui.IsKeyPressed(ImGuiKey.Escape)) ImGui.CloseCurrentPopup();
            }
            finally { ImGui.EndPopup(); }
        }

        // Only a verified, immediate pair can supply this comparison. A receipt,
        // an unapproved retirement and a hypothetical future pairing are distinct.
        public void PairForecast(PairInfo pair, int forms, Action certificates, Action costAndConsent)
        {
            bool stack = Width < 578 * Unit;
            bool slim = Width < 410 * Unit;
            float parentsY = slim ? 82 : 46;
            float statsY = parentsY + (stack ? 116 : 58);
            float below = statsY + (slim ? 156 : 96);
            Section("PairForecast", below + (stack ? 464 : 342), () =>
            {
                float u = Unit, w = Width;
                var origin = Cursor;
                Caption(origin + new Vector2(0, 7 * u), "下一胎预估", w);
                FormLink(origin + new Vector2(0, slim ? 40 * u : 0), w, forms, certificates, true);
                void Parent(int index, ParentInfo bird)
                {
                    float width = stack ? w : (w - 12 * u) / 2;
                    var p = origin + new Vector2(stack ? 0 : index * (width + 12 * u),
                        (parentsY + (stack ? index * 58 : 0)) * u);
                    var box = new Vector2(width, 44 * u);
                    Solid(p, box, finish.Low);
                    Border(p, box, u, finish.Trim);
                    var label = Ellipsis(bird.Label, width - 108 * u);
                    Print(p + new Vector2(13, 14) * u, label, finish.Sub, relief:false);
                    var coat = Ellipsis(bird.Coat, 67 * u);
                    var at = p + new Vector2(width - Measure(coat) - 14 * u, 14 * u);
                    var chip = at - new Vector2(26, 1) * u;
                    if (bird.Tint is { } tint) Solid(chip, new(19 * u), tint);
                    Border(chip, new(19 * u), u, finish.Rim);
                    Print(at, coat, finish.Aqua, relief:false);
                    if (ImGui.IsMouseHoveringRect(p, p + box)) ImGui.SetTooltip(bird.Details());
                }
                Parent(0, pair.Father);
                Parent(1, pair.Mother);

                void Chance(int index, string name, string value)
                {
                    float width = slim ? w : (w - 24 * u) / 3;
                    var pos = origin + new Vector2(slim ? 0 : index * (width + 12 * u),
                        (statsY + (slim ? index * 52 : 0)) * u);
                    var box = new Vector2(width, (slim ? 42 : 82) * u);
                    Solid(pos, box, finish.Low);
                    Border(pos, box, u, finish.Trim);
                    float size = slim || width < 134 * u ? 1 : 20f / 16;
                    float x = slim ? width - 14 * u - Measure(value) : (width - FaceWidth(value, size)) / 2;
                    Print(pos + new Vector2(x, (slim ? 13 : 18) * u), value, Ink, size, false);
                    x = slim ? 14 * u : (width - FaceWidth(name, .875f)) / 2;
                    Print(pos + new Vector2(x, (slim ? 14 : 51) * u), name, finish.Sub, .875f, false);
                    if (ImGui.IsMouseHoveringRect(pos, pos + box)) ImGui.SetTooltip(pair.Help);
                }
                Chance(0, "登记全 4 星", pair.Stars);
                Chance(1, "命中羽色", pair.Colour);
                Chance(2, "本胎达标", pair.Success);
                ImGui.SetCursorScreenPos(origin + new Vector2(0, below * u));
                costAndConsent();
            });
        }
    }
}
