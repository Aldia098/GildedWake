using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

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
                new(u / 1024, v / 168), new((u + width) / 1024, (v + height) / 168));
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
            void Row(int kind, string label, float value)
            {
                var e = Em; var start = Cursor; float width = Width;
                string pct = $"{Limit(value):0}%";
                var tone = MeterInk[MeterTint(kind, value)];
                BadgeIcon(start, e * 1.25f, kind, value);
                Label(start + new Vector2(e * 1.6f, e * .1f), Ellipsis(label, width - Measure(pct) - e * 2),
                    kind == EnergyMeter && value <= 30 ? tone : Ink);
                Label(start + new Vector2(width - Measure(pct), e * .1f), pct, tone);
                Gauge(start + new Vector2(0, e * 1.51f), new(width, 1.5f * e), kind, value);
                Advance(start, e * 3.14f);
            }
            Row(RouteMeter, $"赛程   ·   第 {place} 名", position);
            Row(EnergyMeter, "体力", stamina);
        }

        public void Experience(string label, float ratio)
        {
            ImGui.TextWrapped(label);
            var start = Cursor;
            Gauge(start, new(Width, Em * 1.25f), ExperienceMeter, ratio * 100);
            Advance(start, Em * 1.25f);
        }

        public void TaskGauge(float ratio)
        {
            var start = Cursor;
            Gauge(start, new(Width, Em), TaskMeter, ratio * 100);
            Advance(start, Em);
        }

        public void Attribute(int i, string name, string stars, int current, int maximum, bool passport = false)
        {
            int kind = FirstStat + i;
            string value = $"{current} / {maximum}";
            float pct = maximum > 0 ? current * 100f / maximum : 0;
            if (priorStat[i] != pct)
            {
                statTime[i] = !Calm && priorStat[i] >= 0 && pct > priorStat[i] ? Clock : -10000;
                priorStat[i] = pct;
            }
            var pos = Cursor;
            float w = Width, e = Em, valueW = Measure(value), text = e * 1.49f;
            float labelWidth = Math.Max(e * 4.25f, Measure(name));
            float starsWidth = Math.Max(4.1f * e, Measure(stars));
            float left = text + labelWidth + starsWidth + e;
            float right = w - Math.Max(5.6f * e, valueW) - (passport ? .4f : .58f) * e;
            bool compact = right - left < 7.5f * e;
            float starsAt = text + labelWidth + e * .5f;
            bool noBadge = w < starsAt + starsWidth + valueW + e * .4f;
            if (noBadge)
            {
                text = 0;
                starsAt = Math.Min(labelWidth + .3f * e, w - valueW - starsWidth - .34f * e);
            }
            else BadgeIcon(pos, 1.18f * e, kind, pct);
            float y = .08f * e;
            bool stacked = starsAt - text < 2.8f * e;
            if (stacked) starsAt = 0;
            string stat = Ellipsis(name, stacked ? w - valueW - .5f * e : starsAt - text);
            Print(pos + new Vector2(text, y), stat, Ink, passport ? 15f / 16 : 1, false);
            Print(pos + new Vector2(starsAt, y + (stacked ? e * 1.1f : 0)), stars, Gold, passport ? 14f / 16 : 1, false);
            if (passport)
            {
                string rest = $"/ {maximum}";
                float rightText = w - FaceWidth(rest, 14f / 16);
                Print(pos + new Vector2(rightText - Measure(current.ToString()) - .5f * e, y), current.ToString(), Ink);
                Print(pos + new Vector2(rightText, y + Unit), rest, finish.Sub, 14f / 16, false);
            }
            else Label(pos + new Vector2(w - valueW, y), value, Ink);
            float line = compact ? (stacked ? 2.4f : 1.4f) * e : 0;
            Gauge(pos + new Vector2(compact ? 0 : left, line), new(compact ? w : right - left, e * 1.125f),
                kind, pct, Clock - statTime[i]);
            Advance(pos, line + e * 1.5f);
        }
    }
}
