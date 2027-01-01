using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.Json;
using Dalamud.Bindings.ImGui;

namespace Saucy;

public unsafe partial class PluginUI
{
    private static void CheckRaceMotion(StarryView view, Action<int, int, float> resize, Action<RibbonStatus> draw,
        List<(string Art, Vector2 A, Vector2 B, Vector2 U, Vector2 V)> ink,
        Action<bool, string> check, string folder, bool film)
    {
        var io = ImGui.GetIO();
        var samples = new List<object>();
        float Frame(uint zone, float? percent, bool running = true, bool finished = false)
        {
            view.Race = view.Race.Read(zone, 21, true, running, false, percent, finished);
            var strip = RibbonStatus.RaceStrip(view.Race, 2, 83, "排队中");
            draw(strip);
            return ink.Single(t => t.Art == "runner").A.X;
        }

        foreach (var (width, scale) in new[] { (976, 1.75f), (976, 1f), (760, 1.25f), (590, 2f) })
        foreach (int fps in new[] { 60, 30, 144 })
        foreach (int interval in new[] { 1, 5, 10, 20 })
        {
            int w = (int)(width * scale), h = (int)(186 * scale);
            resize(w, h, scale);
            io.DeltaTime = 1f / fps;
            const uint zone = 391;
            view.Calm = false;
            Frame(144, null, false);
            Frame(zone, 0, false);
            var positions = new List<float>();
            var widths = new List<float>();
            var rail = new List<float>();
            int frames = fps * 5;
            for (int i = 0; i < frames; i++)
            {
                // Five seconds on a 90-second course. Sample intervals model
                // smooth and batched updates without reading a game process.
                int step = interval == 1 ? 1 : Math.Max(1, (int)Math.Round(fps * interval / 100.0));
                float percent = 61 + (i / step * step) * (100f / (90 * fps));
                var x = Frame(zone, percent);
                check(view.Race.Percent == percent, "display changed race telemetry");
                var bird = ink.Single(t => t.Art == "runner");
                positions.Add(x);
                widths.Add(bird.B.X - bird.A.X);
                var floor = ink.Where(t => t.Art == "mini-floor").ToArray();
                check(floor.Length > 0 && floor.Zip(floor.Skip(1)).All(pair => pair.First.B.X == pair.Second.A.X),
                    "gap in miniature track");
                rail.Add(floor[0].A.X);
                if (film && width == 976 && scale == 1.75f && fps == 60 && interval == 10 && i >= 60 && i < 180)
                    Render.Capture(Path.Combine(folder, $"travel-{i - 60:000}.png"), w, h);
            }
            var dx = positions.Zip(positions.Skip(1), (a,b) => b-a).ToArray();
            var travel = positions.Last() - positions.First();
            int longest = 0, wait = 0;
            foreach (var delta in dx.Skip(fps))
            {
                wait = delta == 0 ? wait+1 : 0;
                longest = Math.Max(longest, wait);
            }
            var shifts = dx.Count(n => n > 0);
            string test = $"{w}px, {fps}fps, sample {interval}";
            check(travel > 25 && dx.All(n => n >= 0 && n <= 1), "stepped or reversed runner: " + test);
            check(longest <= (int)Math.Ceiling(frames / travel) + 1, "runner froze: " + test);
            check(widths.Distinct().Count() == 1, "runner sprite width changed: " + test);
            check(rail.Zip(rail.Skip(1)).All(p => p.First - p.Second <= 3), "stepped ground: " + test);
            samples.Add(new {width, scale, fps, interval, shifts, travel, longest, max = dx.Max(), widths = widths.Distinct().Count(), positions, rail});
            if (fps == 60 && scale == 1.75f) Console.WriteLine($"Frames {frames}, cadence {interval}: {travel}px in {shifts} moves, largest {dx.Max()}px, hold {longest} frames, widths {widths.Distinct().Count()}");
        }
        io.DeltaTime = 1f / 60;
        resize(1708, 325, 1.75f);
        foreach (uint course in new uint[] { 389, 390, 391 })
        {
            float beginning = Frame(144, null, false);
            check(Frame(course, 0, false) == beginning, "starting line");
            for (int i = 0; i < 6; i++) Frame(course, 42);
            float middle = Frame(course, 42.6f);
            float partial = Frame(course, 42.6f);
            check(partial > middle, "no interpolation");
            for (int i = 0; i < 18; i++) check(Frame(course, null) == partial, "lost a reading and kept moving");
            for (int i = 0; i < 10; i++) Frame(course, 42.6f);
            float recovered = Frame(course, 42.6f);
            view.Calm = true;
            check(recovered > partial && recovered == Frame(course, 42.6f), "frozen when the same reading returns");
            view.Calm = false;
            float resume = Frame(course, 43);
            for (int i = 0; i < 45; i++) Frame(course, 43);
            float resting = Frame(course, 43);
            check(resting >= resume && resume >= partial && Frame(course, 43) == resting, "drift at constant progress");
            view.Calm = true;
            check(Frame(course, 43) == resting, "reduced motion changed actual progress");
            float manual = Frame(course, 44);
            check(manual > resting && Frame(course, 44) == manual, "reduced motion should use measured positions");
            view.Calm = false;
            check(Frame(course, 37) < manual, "authoritative correction ignored");
            float nearEnd = Frame(course, 99);
            float end = Frame(course, 100, false, true);
            check(end > nearEnd && view.Race.Ended && ink.Any(t => t.Art == "mini-pop"), "late finish");
            check(Frame(144, null, false) == beginning, "new queue retained a stale distance");
            float position = Frame(course, 64);
            check(Frame(course == 390 ? 389u : 390u, 65) > position, "interpolated from a different course");
        }
        File.WriteAllText(Path.Combine(folder, "travel.json"), JsonSerializer.Serialize(samples));
        Console.WriteLine($"Runner: {samples.Count} speed, feed interval and display size checks.");
    }
}
