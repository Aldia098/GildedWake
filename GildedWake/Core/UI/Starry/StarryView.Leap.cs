using Dalamud.Bindings.ImGui;
using System;
using System.Numerics;

namespace Saucy;

public partial class PluginUI
{
    // Tier 1 gold, 2 silver, 3 bronze. Collected, checking and pending-route are separate states.
    internal readonly record struct LeapMedal(int Tier, bool Collected, bool Checking, int Order);
    private sealed partial class StarryView
    {
        public void LeapGauge(bool medals, int amount, int total)
        {
            if (total <= 0) return;
            int kind = medals ? ExperienceMeter : TaskMeter;
            string label = medals ? "已拿到" : "当前路线";
            string count = $"{amount} / {total} {(medals ? "枚" : "跳")}";
            float value = 100f * Math.Clamp(amount, 0, total) / total;
            var start = Cursor;
            float e = Em, width = Width, right = width - Measure(count);
            BadgeIcon(start, e * 1.2f, kind, value);
            Label(start + new Vector2(e * 1.5f, e * .1f), Ellipsis(label, Math.Max(0, right - e * 2)), Ink);
            Label(start + new Vector2(Math.Max(0, right), e * .1f), count, MeterInk[MeterTint(kind, value)]);
            Gauge(start + new Vector2(0, e * 1.45f), new(width, 1.25f * e), kind, value);
            Advance(start, e * 2.9f);
        }

        public void MedalLine(ReadOnlySpan<LeapMedal> medals)
        {
            if (medals.Length == 0) return;
            float unit = MathF.Max(1, MathF.Floor(MathF.Min(Em * 1.8f, Width / medals.Length) / 11));
            float w = MathF.Min(Em * 2.5f, Width / medals.Length);
            var start = Cursor;
            for (int i = 0; i < medals.Length; ++i)
            {
                var mark = medals[i];
                uint color = mark.Tier switch { 1 => Gold, 2 => 0xACD6FF, _ => 0xF59660 };
                if (!mark.Collected && mark.Order == 0 && !mark.Checking) color = Line;
                var pos = start + new Vector2(MathF.Floor(i * w + (w - unit * 9) / 2), 0);
                void Dot(int x, int y, int a, int b, uint c) =>
                    Fill(pos + new Vector2(x,y) * unit, new Vector2(a,b) * unit, c);
                Dot(1,0,3,3,mark.Collected ? 0x4DC9C3 : Line);
                Dot(5,0,3,3,mark.Collected ? 0x41A5B3 : Ocean);
                Dot(2,2,5,1,color);
                Dot(1,3,7,5,color);
                Dot(2,8,5,1,color);
                Dot(2,4,5,4,mark.Collected ? color : Night);
                Dot(3,3,3,5,mark.Collected ? color : Night);
                if (mark.Collected)
                {
                    Dot(2,5,2,1,Night);
                    Dot(3,6,2,1,Night);
                    Dot(4,5,2,1,Night);
                    Dot(5,4,2,1,Night);
                    Dot(2,3,2,1,Ink);
                }
                if (mark.Checking || mark.Order == 1 && !mark.Collected)
                    Dot(1,10,7,1,Calm || StageFrame < 14 ? Mint : Ink);
            }
            Advance(start, unit * 12);
        }
    }
}
