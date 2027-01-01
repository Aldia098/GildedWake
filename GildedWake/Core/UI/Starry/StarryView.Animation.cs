using Dalamud.Bindings.ImGui;
using System;
using System.Numerics;

namespace Saucy;

public partial class PluginUI
{
    // The only source of horizontal motion is the local racer's progress in percent.
    // A missing reading while racing keeps the last known position. A queue always resets it.
    private readonly record struct GuideRace(int Track, bool Random, float Percent, bool InRace, bool Running, bool Ended)
    {
        // This uses the same percent format as the original live progress line.
        public string DistanceLabel => InRace ? $"{Percent:0}%" : "起点";
        // Keep the lottery artwork until the game supplies the course territory.
        public int Scene => Random ? 3 : Track;
        public int Anchor => Scene switch { 1 => 119, 2 => 274, 3 => 320, _ => 348 };
        public string Title => Random ? "随机赛道" : Track switch { 1 => "太阳海岸", 2 => "恬静小路", _ => "荒野大道" };
        public string Poster => Random ? "bird-random" : Track switch { 1 => "bird-coast", 2 => "bird-forest", _ => "bird" };
        public GuideRace Read(uint territory, int roulette, bool enabled, bool racing, bool settling, float? progress, bool finished)
        {
            // Confirmed by the Chinese ContentFinderCondition rows in tests/GuideFixtures.
            int live = territory switch { 390 => 0, 389 => 1, 391 => 2, _ => -1 };
            int select = roulette is >= 18 and <= 25 ? (roulette - 18) % 4 : 3;
            int track = live >= 0 ? live : select == 3 ? 0 : select;
            if (!enabled || (live < 0 && !settling))
                return new(track, live < 0 && select == 3, 0, false, false, false);
            if (live < 0) return this with { Running = false };
            bool same = InRace && track == Track;
            if (finished || (same && Ended && settling)) return new(track, false, 100, true, false, true);
            if (progress is float p && float.IsFinite(p))
            {
                p = Math.Clamp(p, 0, 100);
                return new(track, false, p, true, racing && !settling && p < 100, p >= 100);
            }
            if (same && (racing || settling)) return this with { Running = false };
            return new(track, false, 0, false, false, false);
        }

        public const float FlagPixels = 36, MastOffset = 8f / FlagPixels;
        public static (float Pole, float FlagWidth) Flag(float width, float height)
        {
            float flagWidth = MathF.Round(height * FlagPixels / 58);
            float left = MathF.Min(MathF.Round(width * .944f - flagWidth * MastOffset), width - flagWidth - 2);
            return (left + flagWidth * MastOffset, flagWidth);
        }

        public static float Left(float width, float size, float progress, float pole, float flagWidth)
        {
            float end = MathF.Floor(Math.Min(pole - size * .63f, width - size * 74 / 78 - 2));
            float start = MathF.Min(end, MathF.Round(MathF.Max(width * .018f, flagWidth * 31 / FlagPixels - size * .14f)));
            return start + (end - start) * Math.Clamp(float.IsFinite(progress) ? progress : 0f, 0, 100) / 100;
        }
    }

    private readonly record struct GuideBill(NavItem? Item, long Seconds)
    {
        public string Countdown => Seconds < 3600 ? $"{Seconds / 60:00}:{Seconds % 60:00}"
            : $"{Seconds / 3600}:{Seconds / 60 % 60:00}:{Seconds % 60:00}";
    }

    private sealed partial class StarryView
    {
        public GuideRace Race { get; set; }

        // Delay the drawing by at most one short telemetry interval. Interpolate only
        // between observed positions; never predict the next packet or a finish.
        // Numeric readouts and the race controller always use the raw measurements.
        private int paintedCourse = -1;
        private double sampleAt, slideDuration, drawAt;
        private float slideFrom, slideTo, paintedDistance;
        private float RaceDistance(float fraction, bool held = false)
        {
            double now = ImGui.GetTime();
            bool reset = Calm || !Race.InRace || Race.Ended || paintedCourse != Race.Scene ||
                now - drawAt > .5 || fraction <= 0 || fraction >= 1 || fraction < slideTo || fraction - slideTo > .03f;
            paintedCourse = Race.Scene;
            drawAt = now;
            if (reset || held || !Race.Running)
            {
                // A missing reading preserves the last painted position, including
                // an unfinished slide. A new course or result takes effect at once.
                if (reset || fraction != slideTo) paintedDistance = fraction;
                sampleAt = now;
                slideDuration = 0;
                slideTo = fraction;
                return slideFrom = paintedDistance;
            }
            double elapsed = now - sampleAt;
            if (slideDuration > 0)
                paintedDistance = float.Lerp(slideFrom, slideTo, (float)Math.Clamp(elapsed / slideDuration, 0, 1));
            // When the HUD comes back it can report the same target as before
            // the interruption. Finish that suspended move even at a standstill.
            bool resumed = slideDuration == 0 && paintedDistance != slideTo;
            if (fraction != slideTo || resumed)
            {
                slideFrom = paintedDistance;
                slideTo = fraction;
                slideDuration = resumed ? .1 : Math.Clamp(elapsed, .001, .35);
                sampleAt = now;
            }
            return paintedDistance;
        }
        public bool Calm { get; set; }
        private static long Clock => (long)(ImGui.GetTime() * 1000);
        // animateGuide leaves the canvases behind a dialog at their last pose.
        // The dialog itself, the live meters and the compact ribbon keep their clocks.
        private long? heldScene;
        private long SceneClock
        {
            get
            {
                if (!nav.Minimized && (nav.Library || activeDialog != null))
                    return heldScene ??= Clock;
                heldScene = null;
                return Clock;
            }
        }

        private int StageFrame => Calm ? 0 : (int)(SceneClock / 92 % 24);
        private int StrideFrame => Race.Running
            ? Calm ? 11 : (int)(SceneClock / 53 % 12)
            : Calm ? 12 : 12 + (int)(SceneClock / 204 % 12);

        public static (Vector2, Vector2) UV(int frame)
        {
            if (frame < 0) return (Vector2.Zero, Vector2.One);
            int col = frame % 6, row = frame / 6;
            return (new(col / 6f, row / 4f), new((col + 1) / 6f, (row + 1) / 4f));
        }

        private static void Inlay(Vector2 at, Vector2 dims, uint color, bool corners = true)
        {
            Fill(at + new Vector2(0, dims.Y - 3), new(dims.X, 3), Shadow);
            Fill(at, new(dims.X, 2), color);
            Fill(at, new(2, dims.Y - 3), color);
            Fill(at + new Vector2(dims.X - 2, 0), new(2, dims.Y - 3), Line);
            if (!corners || dims.X < 34 || dims.Y < 34) return;
            foreach (int y in Boundary)
                foreach (int x in Boundary)
                {
                    var p = at + new Vector2(x == 0 ? 5 : dims.X - 13, y == 0 ? 5 : dims.Y - 13);
                    Fill(p + new Vector2(0, y * 6), new(8, 2), color);
                    Fill(p + new Vector2(x * 6, 0), new(2, 8), color);
                }
        }
        private static readonly int[] Boundary = [0, 1];

        private static void DotPaper(Vector2 origin, Vector2 size, bool cabinet = false)
        {
            if (!ImGui.IsRectVisible(origin, origin + size)) return;
            // Bound the number of quads even at very high UI resolutions.
            float step = MathF.Ceiling(Math.Max(14 * Unit, Math.Max(size.X / 86, size.Y / 50)));
            float start = (cabinet ? 1 : 6) * Unit;
            for (float y = start; y < size.Y - 3; y += step)
                for (float x = start; x < size.X - 3; x += step)
                    Fill(origin + new Vector2(x, y), new(MathF.Round(2 * Unit)),
                        cabinet ? 0xA698E2u : 0xA68EDBu, cabinet ? (byte)28 : (byte)26);
        }

        internal bool RescueEast;
        internal int RescuePose = -1;

        private void Painting(NavItem key, Vector2 pos, Vector2 box)
        {
            var art = key switch
            {
                NavItem.ChocoboRacing => Race.Poster,
                NavItem.Cliffhanger when RescueEast => "colossus",
                _ => StarNavigation.Find(key).Art
            };
            int pose = key == NavItem.Cliffhanger && RescuePose >= 0 ? RescuePose : StageFrame;
            Painting(art, pos, box, pose);
        }

        private void Painting(string art, Vector2 pos, Vector2 box, int pose)
        {
            Fill(pos, box, Night);
            DotPaper(pos, box);
            float width = MathF.Floor(Math.Min(box.X - 4, (box.Y - 4) * 160 / 112));
            var size = new Vector2(width, MathF.Floor(width * 112 / 160));
            var corner = pos + (box - size) * .5f;
            Art("stage-" + art, corner, size, frame: pose);
            Inlay(pos, box, Line, false);
        }

        public GuideBill TourBill;

        private void Promenade(Vector2 pos, Vector2 size, float space, float inset)
        {
            float width = size.X, height = size.Y;
            // Only the night skyline can be clipped, never the primary scene or caption.
            float edge = (inset - 8) * Unit;
            float skyWidth = width - 2 * edge;
            float skyHeight = skyWidth * 2;
            var bottom = pos + new Vector2(edge, height - edge);
            var top = bottom - new Vector2(0, MathF.Floor(Math.Min(skyHeight, space)));
            var drawList = ImGui.GetWindowDrawList();
            drawList.PushClipRect(top, bottom + new Vector2(skyWidth, 0), true);
            Art("promenade", bottom - new Vector2(0, skyHeight), new(skyWidth, skyHeight), 214,
                Calm ? 0 : (int)(SceneClock / 184 % 24));
            // Fade the upper edge as the panel moves across balloons and lights.
            float step = MathF.Max(1, MathF.Floor(Math.Min(36 * Unit, space * .27f) / 10));
            for (int band = 0; band < 10; ++band)
                Fill(top + new Vector2(0, band * step), new(skyWidth, step), finish.Card, (byte)(255 - 25 * band));
            drawList.PopClipRect();
        }

        private void DrawTourBill(Vector2 at, float w, float height)
        {
            float e = Em;
            if (TourBill.Item is not { } item)
            {
                Center(at, new(w, height), "两小时内暂无可参加场次", Muted);
                return;
            }
            string stamp = TourBill.Countdown;
            var entry = StarNavigation.Find(item);
            float u = Unit, pad = Narrow ? 0 : 5 * u;
            bool across = height < 50 * u;
            float first = across ? 120 * u : w - 2 * pad;
            at.X += pad;
            var labelSize = new Vector2(first, across ? height : 22 * u);
            LineText(at, labelSize, "下一场", finish.Sub, 14, shadow: false);
            LineText(at, labelSize, stamp, finish.Sun, 18, 1);
            var icon = at + new Vector2(across ? first + 16 * u : 0, across ? (height - 32 * u) / 2 : 25 * u);
            Art(StarNavigation.Symbol(entry), icon, new(32 * u));
            LineText(icon + new Vector2(41 * u, 0), new(at.X + w - 2 * pad - icon.X - 41 * u, 32 * u), entry.Label,
                finish.Aqua, Narrow ? 14 : 16);
        }

        private void RaceStrip(Vector2 at, Vector2 size, bool labels)
        {
            float e = Em;
            var dl = ImGui.GetWindowDrawList();
            dl.PushClipRect(at, at + size, true);
            Fill(at, size, Night);
            float skyWidth = MathF.Max(size.X, MathF.Round(size.Y * 480 / 58));
            Vector2 skyAt = at + new Vector2(MathF.Round((size.X - skyWidth) * Race.Anchor / 480), 0);
            Vector2 skySize = new(skyWidth, size.Y);
            Art("road" + Race.Scene, skyAt, skySize);
            Art("breeze" + Race.Scene, skyAt, skySize, frame: StageFrame);
            var (pole, flagWidth) = GuideRace.Flag(size.X, size.Y);
            float flagX = pole - flagWidth * GuideRace.MastOffset;
            Art("start-flag" + Race.Scene, at, new(flagWidth, size.Y), frame: StageFrame);
            Art("finish-flag" + Race.Scene, at + new Vector2(flagX, 0), new(flagWidth, size.Y), frame: StageFrame);
            float w = MathF.Round(Math.Min(size.Y * (labels ? .93f : 1.09f), size.X * .32f));
            var birdSize = new Vector2(w, MathF.Round(w * 58 / 78));
            float fraction = RaceDistance(Race.Percent / 100);
            float x = MathF.Round(GuideRace.Left(size.X, w, fraction * 100, pole, flagWidth));
            // Feet sit at row 53 of the 58-pixel frame, just above the progress line.
            Art("runner", at + new Vector2(x, MathF.Round(size.Y * .94f - birdSize.Y * 53 / 58)),
                birdSize, frame: StrideFrame);
            if (labels)
            {
                var title = Race.Title;
                var distance = Race.DistanceLabel;
                // Keep the title clear of the starting pennant and its finial.
                var left = at + new Vector2(flagWidth, e * .42f);
                var right = at + new Vector2(flagX - Measure(distance) - e * 1.28f, e * .42f);
                Fill(left, new(Measure(title) + .86f * e, e * 1.55f), Night, 230);
                Fill(right, new(Measure(distance) + .86f * e, e * 1.55f), Night, 230);
                Label(left + new Vector2(.43f, .25f) * e, title);
                Label(right + new Vector2(.43f, .25f) * e, distance, Gold);
            }
            dl.PopClipRect();
            Box(at, size, Line);
            Fill(at + new Vector2(0, size.Y - 3), new(size.X, 3), Night);
            Fill(at + new Vector2(0, size.Y - 3), new(size.X * fraction, 3), Gold);
        }
        public void RaceScene()
        {
            var corner = Cursor;
            var h = Math.Clamp(Width * 58f / 480, 6.6f * Em, 10.2f * Em);
            RaceStrip(corner, new(Width, h), true);
            Advance(corner, h + 3);
        }
    }
}
