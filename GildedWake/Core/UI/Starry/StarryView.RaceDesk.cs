using Dalamud.Bindings.ImGui;
using System;
using System.Linq;
using System.Numerics;

namespace Saucy;

public partial class PluginUI
{
    private readonly record struct BirdAttribute(string Name, string Stars, int Value, int Max);
    private sealed record RacePassport(GuideBird Bird, int Pedigree, int Rank, int Rating, string Skills, BirdAttribute[] Stats);

    private sealed partial class StarryView
    {
        private bool raceSettings;
        public bool ShowRaceSettings => raceSettings;

        private bool FlatKey(string id, string label, Vector2 at, Vector2 size)
        {
            bool clicked = Hit(id, at, size, out bool hover);
            Tile(at, size, hover);
            Center(at, size, label, hover ? finish.Sun : Ink);
            return clicked;
        }

        private void Field(string id, string name, string value, Vector2 at, float w, bool menu, Action options)
        {
            float u = Unit;
            float left = Measure(name) + 12 * u;
            Print(at + new Vector2(0, 13 * u), name, finish.Sub, relief:false);
            var box = new Vector2(w - left, 42 * u);
            var p = at + new Vector2(left, 0);
            string popup = "###GuideEdit" + id;
            if (Hit(id, p, box, out bool hover)) ImGui.OpenPopup(popup);
            if (menu)
            {
                Solid(p, box, finish.Low);
                Border(p, box, 2 * u, hover ? finish.Aqua : finish.Rail);
            }
            else Tile(p, box, hover);
            var title = Ellipsis(value, box.X - 46 * u);
            Print(p + new Vector2(13, 13) * u, title, hover ? finish.Aqua : Ink, relief: !menu);
            if (hover && title != value) ImGui.SetTooltip(value);
            for (int i = 0; i < 4; ++i)
            {
                if (menu) Solid(p + new Vector2(box.X + (i*1.5f-26)*u, (18+2*i)*u), new((13-3*i)*u,2*u), finish.Aqua);
                else Solid(p + new Vector2(box.X + ((i < 2 ? i : 3-i)*2-24)*u, (16+3*i)*u), new(3*u), finish.Aqua);
            }
            ImGui.SetNextWindowSizeConstraints(new(MathF.Min(box.X, 440 * u), 0),
                new(MathF.Max(360 * u, box.X), 440 * u));
            if (!ImGui.BeginPopup(popup)) return;
            try
            {
                options();
                if (ImGui.IsKeyPressed(ImGuiKey.Escape)) ImGui.CloseCurrentPopup();
            }
            finally { ImGui.EndPopup(); }
        }

        // Popups edit the existing persistent choices. Only the final gold key
        // can start a race, and only if the host reports a valid idle state.
        public bool RaceDesk(string track, string target, string? blocked, string? notice, Action courses, Action goals)
        {
            float u = Unit, width = Width;
            var origin = Cursor;
            float y = (blocked == null && notice == null ? 37 : 10) * u;
            Caption(origin + new Vector2(0, y), "本次比赛", width);
            Field("Track", "赛道", track, origin + new Vector2(0, y + 41 * u), width, true, courses);
            Field("RaceGoal", "比赛目标", target, origin + new Vector2(0, y + 97 * u), width, false, goals);
            float actions = y + 173 * u;
            if ((blocked ?? notice) is { Length: > 0 } message)
            {
                JoinBelow(origin, y + 152 * u);
                ImGui.TextWrapped(message);
                actions = Cursor.Y - origin.Y + 4 * u;
            }
            var at = origin + new Vector2(0, actions);
            var size = new Vector2((width - 14 * u) / 2, 46 * u);
            if (FlatKey("RaceSettings", raceSettings ? "收起比赛设置" : "比赛设置", at, size))
                raceSettings = !raceSettings;
            at.X += size.X + 14 * u;
            bool start = false;
            if (blocked == null) start = GoldKey("StartRaces", "开始比赛", at, size, false);
            else if (FlatKey("OpenRaising", "前往培养", at, size)) nav.Requested = NavItem.ChocoboBreeding;
            JoinBelow(origin, actions + size.Y + 4 * u);
            return start;
        }

        public void Passport(RacePassport profile)
        {
            var origin = Cursor;
            float w = Width, u = Unit;
            bool stacked = w < 805 * u;
            float gap = 16 * u;
            float left = stacked ? w : MathF.Round(w * .4f);
            float h = 298 * u;
            float right = stacked ? w : w - left - gap;
            float statsHeight = (right < 330 * u ? 540 : right < 560 * u ? 422 : 298) * u;
            PanelBody("Passport", origin, new(left, h), () => Identity(profile));
            var other = origin + (stacked ? new Vector2(0, h + gap) : new Vector2(left + gap, 0));
            PanelBody("RaceStats", other, new(right, statsHeight), () =>
            {
                var pos = Cursor;
                float inner = Width;
                int full = profile.Stats.Count(stat => stat.Stars == "★★★★");
                var title = full == 5 ? "五项全 4 星" : $"满星属性 {full} / 5";
                Caption(pos + new Vector2(0, 7 * u), title, inner);
                bool wrap = FaceWidth(profile.Skills, 14f / 16) + Measure(title) * 1.24f + 48 * u > inner;
                var skills = Ellipsis(profile.Skills, inner * 16 / 14);
                Print(pos + (wrap ? new Vector2(0, 33 * u) : new Vector2(inner - FaceWidth(skills, 14f / 16), 9 * u)),
                    skills, finish.Sub, 14f / 16, false);
                JoinBelow(pos, (wrap ? 65 : 59) * u);
                for (int i = 0; i < profile.Stats.Length; i++)
                {
                    var stat = profile.Stats[i];
                    if (inner >= 515 * u && !wrap)
                        ImGui.SetCursorScreenPos(pos + new Vector2(0, (59 + i * 41.6f) * u));
                    Attribute(i, stat.Name, stat.Stars, stat.Value, stat.Max, passport:true);
                }
            });
            JoinBelow(origin, (stacked ? h + gap + statsHeight : MathF.Max(h, statsHeight)) + gap);
        }

        private void Identity(RacePassport profile)
        {
            float u = Unit, w = Width;
            var pos = Cursor;
            var bird = profile.Bird;
            var size = new Vector2(w, 113 * u);
            Solid(pos, size, finish.Base);
            DotPaper(pos, size);
            Border(pos, size, 2 * u, finish.Rail);
            var center = pos + new Vector2(w / 2, 56 * u);
            var dl = ImGui.GetWindowDrawList();
            dl.AddCircleFilled(center, 51 * u, Shade(finish.High), 48);
            dl.AddCircle(center, 53 * u, Shade(finish.Rail), 48, u);
            dl.AddCircle(center, 47 * u, Shade(finish.Edge), 48, u);
            Art("portrait", center - new Vector2(54 * u), new(108 * u));
            for (int side = 0; side < 2; ++side)
            {
                string stamp = side == 0 ? "G" + profile.Pedigree : "Lv." + profile.Rank;
                var badge = new Vector2(Measure(stamp) + 14 * u, 28 * u);
                var at = pos + new Vector2(side == 0 ? 8 * u : w - badge.X - 8 * u, 75 * u);
                Solid(at, badge, finish.Low);
                Border(at, badge, u, finish.Rail);
                Center(at, badge, stamp, finish.Sun);
                if (w > 270 * u)
                {
                    var glint = pos + new Vector2(w * (side == 0 ? .15f : .85f), (side == 0 ? 32 : 39) * u);
                    uint tint = !Calm && (Clock / 630 % 2 == side) ? finish.Sun : finish.Edge;
                    Solid(glint - new Vector2(5, 1) * u, new Vector2(10, 2) * u, tint);
                    Solid(glint - new Vector2(1, 5) * u, new Vector2(2, 10) * u, tint);
                }
            }
            var nameAt = pos + new Vector2(0, 130 * u);
            if (bird.Colour is { } color)
            {
                Solid(nameAt, new(19 * u), color);
                Border(nameAt, new(19 * u), u, finish.Rail);
            }
            Print(nameAt + new Vector2(25 * u, 0), Ellipsis(bird.Coat,w - Measure(bird.Division) - 33 * u), Ink);
            Print(nameAt + new Vector2(w - Measure(bird.Division), 0), bird.Division, finish.Aqua);
            var xpAt = pos + new Vector2(0, 168 * u);
            BadgeIcon(xpAt, 18 * u, ExperienceMeter, bird.Done * 100);
            string xpTitle = profile.Rank >= 50 ? "等级经验   Lv.50" : $"等级经验   Lv.{profile.Rank} → Lv.{profile.Rank+1}";
            if (Measure(xpTitle) > w - Measure(bird.Experience) - 34 * u) xpTitle = "等级经验";
            Print(xpAt + new Vector2(24 * u, 0), xpTitle, Ink, 15f / 16);
            Print(xpAt + new Vector2(w - FaceWidth(bird.Experience, 15f / 16), 0), bird.Experience, finish.Sun, 15f / 16);
            Gauge(pos + new Vector2(0, 191 * u), new(w, 20 * u), ExperienceMeter, bird.Done * 100);
            var foot = pos + new Vector2(0, 218 * u);
            string note = $"评分 {profile.Rating}   {bird.Training}";
            if (w < Measure(note) + 100 * u) note = bird.Training;
            Print(foot + new Vector2(0, 7 * u), note, finish.Sub, 14f / 16, false);
            if (TextLink("BirdDetails", "详细属性 ›", foot + new Vector2(w - 96 * u, 0), new(96 * u, 30 * u)))
                ImGui.OpenPopup("###BirdDetails");
            if (ImGui.BeginPopup("###BirdDetails"))
            {
                try
                {
                    ImGui.TextUnformatted($"{bird.Coat}    {bird.Rank}");
                    ImGui.TextUnformatted($"{bird.Division}    评分 {profile.Rating}");
                    ImGui.TextUnformatted(profile.Skills);
                    ImGui.Separator();
                    foreach (var s in profile.Stats)
                        ImGui.TextUnformatted($"{s.Name}   {s.Stars}    {s.Value} / {s.Max}");
                    if (ImGui.Button("关闭") || ImGui.IsKeyPressed(ImGuiKey.Escape)) ImGui.CloseCurrentPopup();
                }
                finally { ImGui.EndPopup(); }
            }
            JoinBelow(pos, 249 * u);
        }
    }
}
