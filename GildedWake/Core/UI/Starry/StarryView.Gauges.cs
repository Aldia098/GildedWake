using Dalamud.Bindings.ImGui;
using System;
using System.Numerics;

namespace Saucy;

public partial class PluginUI
{
    private sealed partial class StarryView
    {
        // Layout of the 1024 x 168 pixel sheet in preview/src/gauges.js.
        // This texture is created once, during export. The in-game renderer only positions and clips sprites.
        private const int RouteMeter = 0, EnergyMeter = 1, ExperienceMeter = 2, TaskMeter = 4, FirstStat = 5;
        private static readonly int[] MeterTints = [1, 2, 3, 3, 1, 1, 3, 2, 5, 4];
        private static readonly uint[] MeterInk = [Muted, 0x95dcff, 0x85f5cd, 0xffda81, 0xffa989, 0xd4b3ff, 0xff8996];
        private static readonly uint[] MeterTip = [Ink, 0xe1faff, 0xd6ffec, 0xfff4bb, 0xffe6b9, 0xf5e7ff, 0xffe6d3];
        private readonly float[] priorStat = [-1, -1, -1, -1, -1];
        private readonly long[] statTime = [-10000, -10000, -10000, -10000, -10000];
        private int meterPalette;
        private static int Nearest(float v) => (int)MathF.Floor(v + .5f);
        private static float Limit(float value) => float.IsFinite(value) ? Math.Clamp(value, 0, 100) : 0;
        public static int MeterTint(int kind, float value) =>
            kind == EnergyMeter && value <= 30 ? value <= 15 ? 6 : 3 : MeterTints[kind];

        public static (int Cap, int Room, int Fill, int Cells) GaugeSize(int w, int h, float percentage)
        {
            int cap = Math.Min(Nearest(h * .5f), (int)(w * .13f)), room = w - cap * 2;
            float value = Limit(percentage);
            int length = value <= 0 ? 0 : value >= 100 ? room : Math.Min(room - 1, Math.Max(1, Nearest(room * value / 100)));
            int groups = Math.Clamp(Nearest(room / (5f * h * .91f)), 1, 16);
            return (cap, room, length, groups * 5);
        }

        private void Plaque(Vector2 at, Vector2 size, float u, float v, float width, float height, byte alpha = 255)
        {
            var min = new Vector2(Nearest(at.X), Nearest(at.Y));
            var max = min + new Vector2(Nearest(size.X), Nearest(size.Y));
            paint("instruments", min, max, Shade(0xffffff, alpha),
                new(u / 1024, v / 168), new((u + width) / 1024, (v + height) / 168), default);
        }

        private void BadgeIcon(Vector2 at, float size, int kind, float value)
        {
            int badge = kind;
            if (kind == EnergyMeter && value <= 30)
                badge = value <= 15 ? (!Calm && Clock / 155 % 9 is 0 or 2 ? 14 : 13) : 12;
            Plaque(at, new(size), badge * 12, 120, 12, 12);
        }

        private void Gauge(Vector2 pos, Vector2 bounds, int kind, float value, long change = -1)
        {
            int w = Nearest(bounds.X), h = Nearest(bounds.Y);
            if (w < 8 || h < 6 || !ImGui.IsRectVisible(pos, pos + bounds)) return;
            pos = new(Nearest(pos.X), Nearest(pos.Y));
            value = Limit(value);
            var (cap, room, length, cells) = GaugeSize(w, h, value);
            int tint = MeterTint(kind, value), offset = 12 * Math.Clamp(meterPalette, 0, 2);
            float unit = h / 12f;
            int top = Nearest(unit * 3), lightH = Nearest(unit * 9) - top;
            int end = cap + length;
            bool main = kind is RouteMeter or EnergyMeter;
            int stat = kind - FirstStat;
            long time = Clock / 65 * 65;
            Plaque(pos, new(cap, h), 960, offset, 6, 12);
            Plaque(pos + new Vector2(w - cap, 0), new(cap, h), 966, offset, 6, 12);
            Plaque(pos + new Vector2(cap, 0), new(room, h), 0, offset, cells * 12, 12);
            if (length > 0)
            {
                var dl = ImGui.GetWindowDrawList();
                dl.PushClipRect(pos + new Vector2(cap, top), pos + new Vector2(end, top + lightH), true);
                try
                {
                    Plaque(pos + new Vector2(cap, 0), new(room, h), 0, (tint + 2) * 12, cells * 12, 12);
                    if (value < 100)
                    {
                        float edge = MathF.Ceiling(unit * 1.5f), tip = MathF.Ceiling(unit * .65f);
                        Fill(pos + new Vector2(end - edge, top), new(edge, lightH), MeterInk[tint]);
                        Fill(pos + new Vector2(end - tip, top), new(tip, lightH), MeterTip[tint]);
                    }
                    if (!Calm)
                    {
                        int period = stat >= 0 ? 8500 : main ? 4200 : 6300;
                        int delay = stat >= 0 ? stat * 100 : kind == EnergyMeter ? 640 : 0;
                        float phase = (time + period - delay) % period / (main ? 1800f : 1300f);
                        if (phase < 1 && length > 1.4f * h)
                        {
                            float x = cap - h + MathF.Floor((length + h * 2) * phase / unit) * unit;
                            Plaque(pos + new Vector2(x, top), new(h, lightH), 960, 48, 12, 6, (byte)(stat >= 0 ? 166 : 255));
                            Plaque(pos + new Vector2(x - h * .7f, top), new(h * .6f, lightH), 960, 48, 12, 6, (byte)(stat >= 0 ? 76 : 117));
                        }
                        if (kind == EnergyMeter && value <= 15 && time / 165 % 8 < 3)
                            Fill(pos + new Vector2(cap, top), new(length, lightH), 0xffd6a4, 54);
                        if (stat >= 0 && change is >= 0 and < 900)
                        {
                            int boost = Math.Min(length, Nearest(Math.Max(unit, room * .05f)));
                            Fill(pos + new Vector2(end - boost, top), new(boost, lightH), 0xfff5b7, (byte)(change < 350 ? 181 : 102));
                        }
                    }
                }
                finally { dl.PopClipRect(); }
            }
            if (h >= 16 && room > 103)
            {
                for (int j = 1; j < 4; j++)
                {
                    int x = cap + Nearest(room * j / 4f) - Nearest(unit * 1.5f);
                    Plaque(pos + new Vector2(x, 0), new(3 * unit, top), 975, 0, 3, 3);
                    Plaque(pos + new Vector2(x, top + lightH), new(3 * unit, h - top - lightH), 979, 9, 3, 3);
                }
            }
            if (Calm || length <= 0 || h > w) return;
            bool boosted = stat >= 0 && change is >= 0 and < 990;
            long local = (time + (kind == EnergyMeter ? 1050 : 0)) % (kind == EnergyMeter && value <= 15 ? 1300 : 2850);
            int sparkle = boosted ? (int)(change / 95 % 5) : main ? (int)(local / 95) : 5;
            if (sparkle is > 0 and < 5)
                Plaque(pos + new Vector2(Math.Clamp(end - h * .6f, 0, w - h), 0), new(h), 960 + 12 * sparkle, 60, 12, 12);
        }


        public void LiveMeters(int place, float position, float stamina)
        {
            // Training shows a compact readout directly under the course.
            float u = Unit, pad = SheetPad;
            var at = Cursor;
            var strip = new Form(this, Width / u - 2 * pad, 6);
            RaceMeters(strip, place, position, stamina);
            strip.Draw(at + new Vector2(pad * u, 0));
            Advance(at, strip.H * u);
        }

        // The active race and the training page both use the form's content
        // rectangle. A window cursor loses the inset after the first row.
        private void RaceMeters(Form form, int place, float position, float stamina)
        {
            void Row(int kind, string label, float raw) => form.Row(48, (at, size) =>
            {
                float u = Unit, value = Limit(raw);
                string pct = $"{value:0}%";
                float right = size.X - Measure(pct);
                uint tone = MeterInk[MeterTint(kind, value)];
                BadgeIcon(at, 20 * u, kind, value);
                Label(at + new Vector2(26, 2) * u, Ellipsis(label, right - 32 * u),
                    kind == EnergyMeter && value <= 30 ? tone : Ink);
                Label(at + new Vector2(right, 2 * u), pct, tone);
                float fill = kind == RouteMeter ? RaceDistance(value / 100) * 100 : value;
                Gauge(at + new Vector2(0, 24 * u), new(size.X, 24 * u), kind, fill);
            });

            Row(RouteMeter, $"赛程   ·   第 {place} 名", position);
            Row(EnergyMeter, "体力", stamina);
        }

        // Temporary game notices live between the task bar and the scrollable page.
        public void StatusLine(string message, float? progress = null)
        {
            var at = Cursor;
            float u = Unit, w = Width;
            float inset = 14 * u;
            var lines = Wrap(message, Math.Max(1, (w - 2 * inset) / u), 15);
            float height = (lines.Length * 22 + 10) * u;
            var size = new Vector2(w, height + (progress.HasValue ? 20 * u : 0));
            Solid(at, size, finish.Low);
            WriteLines(at + new Vector2(inset, 0), new Vector2(w - 2 * inset, height), lines, 15, 22, finish.Aqua);
            if (progress is { } ratio)
                Gauge(at + new Vector2(inset, height), new(Math.Max(1, w - 2 * inset), Em), TaskMeter, ratio * 100);
            JoinBelow(at, size.Y);
        }

        public float StatHeight(float width) => width < 236 ? 60 : WindowWidth <= 580 || width < 340 ? 40 : 23;

        public void Attribute(int i, BirdAttribute stat, Vector2 pos, float width)
        {
            float u = Unit;
            int kind = FirstStat + i;
            float pct = stat.Max > 0 ? stat.Value * 100f / stat.Max : 0;
            if (priorStat[i] != pct)
            {
                statTime[i] = !Calm && priorStat[i] >= 0 && pct > priorStat[i] ? Clock : -10000;
                priorStat[i] = pct;
            }

            bool small = WindowWidth <= 1024;
            float height = StatHeight(width / u);
            bool below = height > 23, stackStars = height > 40;
            int size = small ? 14 : 15;
            float text = 24 * u;
            float stars = (below ? 88 : small ? 90 : 101) * u;
            var line = new Vector2(width, (below ? 21 : 23) * u);
            BadgeIcon(pos + new Vector2(0, 2 * u), 18 * u, kind, pct);
            LineText(pos + new Vector2(text, 0), new(stars - text, line.Y), stat.Name, Ink, size, shadow: false);
            LineText(pos + (stackStars ? new Vector2(0, 20 * u) : new Vector2(stars, 0)),
                new(65 * u, line.Y), stat.Stars, Gold, 14, shadow: false);
            string rest = $"/ {stat.Max}";
            float tail = FaceWidth(rest, (size - 1) / 16f);
            LineText(pos, line, rest, finish.Sub, size - 1, 1, false);
            LineText(pos, new(width - tail - 7 * u, line.Y), stat.Value.ToString(), Ink, size + 1, 1, false);
            float left = below ? 0 : (small ? 157 : 177) * u;
            float right = below ? width : width - (small ? 83 : 95) * u;
            Gauge(pos + new Vector2(left, (below ? height - 16 : 2.5f) * u), new(right - left, (below ? 16 : 18) * u),
                kind, pct, Clock - statTime[i]);
        }
    }
}
