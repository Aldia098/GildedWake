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
        private bool FlatKey(string id, string label, Vector2 at, Vector2 size, bool enabled = true)
        {
            bool clicked = ButtonHit(id, ref at, size, out bool hover, enabled);
            Tile(at, size, hover);
            LineText(at + new Vector2(3 * Unit, 0), size - new Vector2(6 * Unit, 0), label,
                hover ? finish.Aqua : Ink, Stacked ? 14 : 16, .5f, false);
            return clicked;
        }

        public void Passport(RacePassport profile)
        {
            var origin = Cursor;
            float w = Width, u = Unit;
            bool stacked = Narrow || w < 805 * u;
            bool phone = WindowWidth <= 580;
            float gap = (stacked ? 10 : 16) * u;
            float inset = SheetPad * u;
            float left = stacked ? w : MathF.Round(w * (WindowWidth <= 1024 ? .39f : .4f));
            float h = (phone ? 268 : stacked ? 280 : 298) * u;
            float right = stacked ? w : w - left - gap;
            float inner = right - inset * 2;
            int full = profile.Stats.Count(stat => stat.Stars == "★★★★");
            var title = full == 5 ? "五项全 4 星" : $"满星属性 {full} / 5";
            const float skillSize = 14 / 16f;
            bool wrap = FaceWidth(profile.Skills, skillSize) + Measure(title) * 1.24f + 42 * u > inner;
            float head = ((phone ? 41 : stacked ? 44 : 46) + (wrap ? 24 : 0)) * u;
            int count = profile.Stats.Length;
            float row = StatHeight(inner / u) * u;
            float list = Math.Max(0, count * (row + 8 * u) - 8 * u);
            float statsHeight = head + list + 2 * inset;
            if (!stacked) statsHeight = h = Math.Max(h, statsHeight);

            PanelFrame(origin, new(left, h));
            Identity(profile, origin + new Vector2(inset), left - inset * 2, h - inset * 2);
            var other = origin + (stacked ? new Vector2(0, h + gap) : new Vector2(left + gap, 0));
            PanelFrame(other, new(right, statsHeight));
            var pos = other + new Vector2(inset);
            Caption(pos + new Vector2(0, 7 * u), title, inner);
            LineText(pos + new Vector2(0, (wrap ? 32 : 0) * u), new(inner, (wrap ? 23 : 32) * u),
                profile.Skills, finish.Sub, (int)(16 * skillSize), wrap ? 0 : 1, false);
            float extra = Math.Max(0, statsHeight - head - list - 2 * inset) / (count + 1);
            for (int i = 0; i < count; i++)
            {
                float y = head + extra + i * (row + 8 * u + extra);
                Attribute(i, profile.Stats[i], pos + new Vector2(0, y), inner);
            }
            EndPanel(origin, stacked ? h + gap + statsHeight : h);
            PassportDialog(profile);
        }

        private void Identity(RacePassport profile, Vector2 pos, float w, float height)
        {
            float u = Unit;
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
                    byte opacity = Gleam(side);
                    Fill(glint - new Vector2(5, 1) * u, new Vector2(10, 2) * u, finish.Sun, opacity);
                    Fill(glint - new Vector2(1, 5) * u, new Vector2(2, 10) * u, finish.Sun, opacity);
                }
            }
            var nameAt = pos + new Vector2(0, (WindowWidth <= 580 ? 124 : Narrow ? 128 : 130) * u);
            if (bird.Colour is { } color)
            {
                Solid(nameAt, new(19 * u), color);
                Border(nameAt, new(19 * u), u, finish.Rail);
            }
            Print(nameAt + new Vector2(25 * u, 0), Ellipsis(bird.Coat, w - Measure(bird.Division) - 33 * u), Ink);
            Print(nameAt + new Vector2(w - Measure(bird.Division), 0), bird.Division, finish.Aqua);
            var xpAt = pos + new Vector2(0, height - (Narrow ? 86 : 88) * u);
            BadgeIcon(xpAt, 18 * u, ExperienceMeter, bird.Done * 100);
            string xpTitle = profile.Rank >= 50 ? "等级经验   Lv.50" : $"等级经验   Lv.{profile.Rank} → Lv.{profile.Rank + 1}";
            if (Measure(xpTitle) > w - Measure(bird.Experience) - 34 * u) xpTitle = "等级经验";
            float xpScale = LinkFont / 16f;
            Print(xpAt + new Vector2(24 * u, 0), xpTitle, Ink, xpScale);
            Print(xpAt + new Vector2(w - FaceWidth(bird.Experience, xpScale), 0), bird.Experience, finish.Sun, xpScale);
            Gauge(xpAt + new Vector2(0, 23 * u), new(w, 20 * u), ExperienceMeter, bird.Done * 100);
            var foot = pos + new Vector2(0, height - 32 * u);
            string note = $"评分 {profile.Rating}   {bird.Training}";
            if (w < Measure(note) + 100 * u) note = bird.Training;
            Print(foot + new Vector2(0, 7 * u), note, finish.Sub, 14f / 16, false);
            float button = (Stacked ? 85 : 89) * u;
            LinkButton(new("BirdDetails", "详细属性", () => Present("Attributes")),
                foot + new Vector2(w - button, 0), new(button, 32 * u));
        }
    }
}
