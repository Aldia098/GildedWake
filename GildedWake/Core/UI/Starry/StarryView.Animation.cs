using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;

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
            return start + MathF.Round((end - start) * Math.Clamp(float.IsFinite(progress) ? progress : 0f, 0, 100) / 100);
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
        public bool Calm { get; set; }
        private static long Clock => (long)(ImGui.GetTime() * 1000);
        private int StageFrame => Calm ? 0 : (int)(Clock / 92 % 24);
        private int StrideFrame => Race.Running
            ? Calm ? 11 : (int)(Clock / 53 % 12)
            : Calm ? 12 : 12 + (int)(Clock / 204 % 12);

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
        private static readonly int[] Boundary = [0,1];

        private static void DotPaper(Vector2 origin, Vector2 size)
        {
            if (!ImGui.IsRectVisible(origin, origin + size)) return;
            // Bound the number of quads even at very high UI resolutions.
            float step = MathF.Ceiling(Math.Max(14 * Unit, Math.Max(size.X / 86, size.Y / 50)));
            for (float y = 6 * Unit; y < size.Y - 3; y += step)
                for (float x = 6 * Unit; x < size.X - 3; x += step)
                    Fill(origin + new Vector2(x, y), new(MathF.Round(2 * Unit)), 0xA68EDB, 26);
        }

        internal bool RescueEast;
        internal int RescuePose = -1;

        private void Painting(NavItem key, Vector2 pos, Vector2 box)
        {
            Fill(pos, box, Night);
            DotPaper(pos, box);
            float width = MathF.Floor(Math.Min(box.X - 4, (box.Y - 4) * 160 / 112));
            var size = new Vector2(width, MathF.Floor(width * 112 / 160));
            var corner = pos + (box - size) * .5f;
            var art = key switch
            {
                NavItem.ChocoboRacing => Race.Poster,
                NavItem.Cliffhanger when RescueEast => "colossus",
                _ => StarNavigation.Find(key).Art
            };
            int pose = key == NavItem.Cliffhanger && RescuePose >= 0 ? RescuePose : StageFrame;
            Art("stage-" + art, corner, size, frame: pose);
            Inlay(pos, box, Line, false);
        }

        public GuideBill TourBill;

        public void BesideScene(NavItem key, Action body, float height = 0, string? subtitle = null)
        {
            var available = ImGui.GetContentRegionAvail();
            var origin = Cursor;
            float u = Unit;
            bool compact = available.X < Em * 52 || available.Y < Em * 13 && height == 0;
            float width = compact ? available.X : MathF.Round(Math.Min((key == NavItem.GateRunner ? 232 : 330) * u, available.X * .29f));
            float room = height > 0 ? height * u : Math.Max(available.Y - 6 * u, 200 * u);
            Poster(key, width, compact, room, subtitle);
            if (compact)
            {
                float used = Cursor.Y - origin.Y + 8 * u;
                float stack = height > 0 ? room : Math.Max(228 * u, room - used);
                PanelBody(key.ToString(), origin + new Vector2(0, used), new(available.X, stack), body);
                room = used + stack;
            }
            else
            {
                float left = width + 16 * u;
                PanelBody(key.ToString(), origin + new Vector2(left, 0), new(available.X - left, room), body);
            }
            JoinBelow(origin, room + (height > 0 ? 16 * u : 0));
        }

        // Keep the main picture at 10:7. On short windows, the decorative layers go first.
        private void Poster(NavItem key, float width, bool compact, float room, string? subtitleText)
        {
            var pos = Cursor;
            float e = Em;
            string label = StarNavigation.Find(key).Label;
            string sub = subtitleText ?? (key == NavItem.ChocoboRacing ? Race.Title : TagLine(key));
            if (compact)
            {
                float h = Math.Min(6.25f * e, width * .52f);
                var picture = new Vector2(Math.Min(h * 160 / 112, width * .48f), h);
                Painting(key, pos, picture);
                var right = pos + new Vector2(picture.X, 0);
                var bounds = new Vector2(width - picture.X, h);
                PanelFrame(right, bounds, true);
                bool subtitle = sub.Length > 0 && bounds.X > Measure(sub) + e;
                Center(right, bounds - new Vector2(0, subtitle ? 1.5f * e : 0), label, finish.Sun);
                if (subtitle) Center(right + new Vector2(0, 1.5f * e), bounds - new Vector2(0, 1.5f * e), sub, finish.Sub);
                Advance(pos, h);
                return;
            }

            float height = MathF.Floor(room);
            float inset = MathF.Round(11 * Unit);
            float imageWidth = MathF.Floor(Math.Min(width - 2 * inset, (height - 2 * inset - 2.5f * e) / .7f));
            float imageHeight = MathF.Round((imageWidth - 4) * .7f) + 4;
            var pictureAt = pos + new Vector2(MathF.Floor((width - imageWidth) / 2), inset);
            var size = new Vector2(width, height);
            PanelFrame(pos, size, true);
            Painting(key, pictureAt, new(imageWidth, imageHeight));

            var caption = pos + new Vector2(inset, inset + imageHeight);
            float rest = height - inset * 2 - imageHeight;
            float inner = width - 2 * inset;
            bool ticket = key == NavItem.GateRunner && rest >= e * 6.35f;
            float ticketHeight = ticket ? e * 3.85f : 0;
            float textHeight = MathF.Min(rest - ticketHeight, e * 5.5f);
            float textScale = MathF.Min(1.25f, (inner - 16 * Unit) / Measure(label));
            bool twoLines = sub.Length != 0 && textHeight >= 3.4f * e;
            float free = (inner - FaceWidth(label, textScale)) * .5f;
            float mid = (textHeight - (twoLines ? 1.5f * e : 0)) / 2 + 4 * Unit;
            Print(caption + new Vector2(free, mid - e * textScale / 2), label, finish.Sun, textScale);
            if (twoLines)
            {
                var subLabel = Ellipsis(sub, inner - 8 * Unit);
                Print(caption + new Vector2((inner - FaceWidth(subLabel, 15f / 16)) / 2, mid + 17 * Unit), subLabel, finish.Sub, 15f / 16, false);
            }
            if (free > e * 1.6f)
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = MathF.Round(inner * .5f + side * (inner * .5f - free + e * .85f));
                    var a = caption + new Vector2(x, MathF.Round(mid));
                    Solid(a - new Vector2(side == 1 ? 0 : 17, 1) * Unit, new Vector2(17, 2) * Unit, finish.Trim);
                    Solid(a - new Vector2(1, 5) * Unit, new Vector2(2, 10) * Unit, finish.Sun);
                    Solid(a - new Vector2(3, 1) * Unit, new Vector2(6, 2) * Unit, finish.Sun);
                }
            if (ticket) DrawTourBill(caption + new Vector2(0, textHeight), inner, ticketHeight);
            float space = rest - textHeight - ticketHeight + 5 * Unit;
            if (space > 2.3f * e)
            {
                // Only the night skyline can be clipped, never the primary scene or caption.
                float skyWidth = width - 12 * Unit;
                float skyHeight = skyWidth * 2;
                var bottom = pos + new Vector2(6 * Unit, height - 7 * Unit);
                var top = bottom - new Vector2(0, MathF.Floor(Math.Min(skyHeight, space)));
                var drawList = ImGui.GetWindowDrawList();
                drawList.PushClipRect(top, bottom + new Vector2(skyWidth, 0), true);
                Art("promenade", bottom - new Vector2(0, skyHeight), new(skyWidth, skyHeight), 214,
                    Calm ? 0 : (int)(Clock / 184 % 24));
                // Fade the upper edge as the panel moves across balloons and lights.
                float step = MathF.Max(1, MathF.Floor(Math.Min(2.4f * e, space * .27f) / 10));
                for (int band = 0; band < 10; ++band)
                    Fill(top + new Vector2(0, band * step), new(skyWidth, step), finish.Card, (byte)(255 - 25 * band));
                drawList.PopClipRect();
            }
            // Register the full left column for clipping and wheel scrolling.
            ImGui.SetCursorScreenPos(pos);
            ImGui.Dummy(size);
        }

        private void DrawTourBill(Vector2 at, float w, float height)
        {
            float e = Em;
            for (float x = 0; x < w - 6; x += 11) Fill(at + new Vector2(x, 0), new(6, 2), Line);
            if (TourBill.Item is not { } item)
            {
                Center(at, new(w, height), "两小时内暂无可参加场次", Muted);
                return;
            }
            string stamp = TourBill.Countdown;
            Label(at + new Vector2(0, e * .5f), "下一场", Muted);
            Label(at + new Vector2(w - Measure(stamp), e * .5f), stamp, Gold);
            var entry = StarNavigation.Find(item);
            Art(StarNavigation.Symbol(entry), at + new Vector2(0, e * 1.85f), new(e * 1.85f));
            Label(at + new Vector2(2.2f, 2.3f) * e, Ellipsis(entry.Label, w - e * 2.2f), Mint);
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
            float x = GuideRace.Left(size.X, w, Race.Percent, pole, flagWidth);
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
            Fill(at + new Vector2(0, size.Y - 3), new(size.X * Race.Percent / 100, 3), Gold);
        }
        public void RaceScene()
        {
            var corner = Cursor;
            var h = Math.Clamp(Width * 58f / 480, 6.6f * Em, 10.2f * Em);
            RaceStrip(corner, new(Width,h), true);
            Advance(corner, h + 3);
        }
    }
}
