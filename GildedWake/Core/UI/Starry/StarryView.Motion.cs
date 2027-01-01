using Dalamud.Bindings.ImGui;
using System;
using System.Collections.Generic;
using System.Numerics;

namespace Saucy;

public partial class PluginUI
{
    private sealed partial class StarryView
    {
        private string? bowTarget;
        private int bowFrame;
        private long bowStart;
        private string? enteringArea;
        private int guideFrame;
        private long areaStart;
        private readonly Dictionary<string, (int Frame, long Since, bool Over, float From)> cabinets = [];

        // marquee.css littleBow, 550 ms with four discrete steps between keys.
        // Only the image moves. The text, star and ImGui click areas never bounce.
        private static float Steps(long elapsed, int duration, int count = 4) =>
            Math.Clamp(elapsed * count / duration, 0, count) / (float)count;

        private void BeginHover(string id)
        {
            int frame = ImGui.GetFrameCount();
            if (id != bowTarget || frame - bowFrame > 1) bowStart = Clock;
            bowTarget = id;
            bowFrame = frame;
        }

        private void HoverArt(string asset, Vector2 pos, Vector2 size, bool over, bool cabinet = false)
        {
            if (!Calm && (over || cabinet))
            {
                int frame = ImGui.GetFrameCount();
                long now = Clock;
                float lift = 0;
                if (over)
                {
                    long t = now - bowStart;
                    lift = t switch
                    {
                        < 231 => 4 * Steps(t, 231),
                        < 440 => 4 - 5 * Steps(t - 231, 209),
                        < 550 => Steps(t - 440, 110) - 1,
                        _ => 0
                    };
                }
                if (cabinet)
                {
                    // The six arcade emblems also rise four pixels and stay up
                    // until pointer exit. Reverse from the current step on a quick pass.
                    if (!cabinets.TryGetValue(asset, out var prior) || frame - prior.Frame > 1)
                        prior = (frame, now, over, 0);
                    float y = prior.From + ((prior.Over ? 4 : 0) - prior.From) * Steps(now - prior.Since, 140, 2);
                    cabinets[asset] = prior.Over == over ? (frame, prior.Since, over, prior.From) : (frame, now, over, y);
                    lift += y;
                }
                pos.Y -= MathF.Round(lift * Unit);
            }
            Art(asset, pos, size);
        }

        private float SeatOffset(string zone, int index)
        {
            int frame = ImGui.GetFrameCount();
            if (Calm) areaStart = Clock - 250;
            else if (enteringArea != zone || frame - guideFrame > 1) areaStart = Clock;
            enteringArea = zone;
            guideFrame = frame;
            if (Calm) return 0;
            int delay = Math.Min(80, index * 30);
            return MathF.Round(6 * Unit * (1 - Steps(Clock - areaStart - delay, 170)));
        }

        private string? switchKey;
        private int switchFrame;
        private bool switchOn;
        private long switchAt;
        private float switchFrom;

        private float SwitchPosition(string key, bool on)
        {
            int frame = ImGui.GetFrameCount();
            if (Calm || switchKey != key || frame - switchFrame > 1)
            {
                switchKey = key;
                switchOn = on;
                switchFrom = on ? 1 : 0;
            }
            switchFrame = frame;
            float value = switchFrom + ((switchOn ? 1 : 0) - switchFrom) * Steps(Clock - switchAt, 120);
            if (on != switchOn)
            {
                switchAt = Clock;
                switchOn = on;
                switchFrom = value;
            }
            return value;
        }

        private void ActivityLight(Vector2 at)
        {
            float u = Unit;
            float phase = Calm ? 0 : .5f - .5f * MathF.Cos(Clock % 2300 / 2300f * 2 * MathF.PI);
            for (int i = 5; i >= 1; --i)
            {
                float edge = MathF.Round((1 + phase * .5f) * i * u);
                Fill(at - new Vector2(edge), new(10 * u + edge * 2), 0x60FFDC, (byte)(6 + phase * 9));
            }
            Solid(at, new(10 * u), 0x76FBD4);
        }

        private float Pulse()
        {
            long time = Clock % 780;
            if (time >= 312) return 1;
            return 1 + .2f * (time < 156 ? Steps(time, 156, 2) : 1 - Steps(time - 156, 156, 2));
        }

        private byte Gleam(int side)
        {
            if (Calm) return 255;
            long t = (Clock + side * 1800) % 4800;
            return (byte)MathF.Round(255 * (.3f + .7f * Steps(Math.Min(t, 4800 - t), 2400)));
        }
    }
}
