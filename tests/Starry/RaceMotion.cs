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
        // 60 Hz ribbon with the actual irregular progress cadence of a desert race.
        // These are progress ticks (out of 255), not fabricated per-frame percentages.
        int[] updates = [-353, -173, 7, 184, 365, 544, 723, 906, 1082, 1262, 1443];
        int[] ticks = [115, 125, 134, 145, 154, 163, 172, 182, 192, 201, 211];
        // Reconstruct travel between sparse readings from sampled speeds in yalms/s.
        float[] speeds = [17.2f, 17f, 19.3f, 18.5f, 15.5f, 18.9f, 17.8f, 17.9f, 18.2f, 17f, 19.6f];
        resize(1701, 325, 1.75f);
        void Replay(bool coordinates)
        {
            string name = coordinates ? "desert" : "progress-only";
            Frame(144, null, false);
            int packet = 0;
            float along = 0;
            var ribbon = new List<float>();
            var floorX = new List<float>();
            for (int i = updates[0]; i < 1594; i++)
            {
                if (packet + 1 < updates.Length && i == updates[packet + 1]) packet++;
                float pct = ticks[packet] / 255f * 100;
                along += speeds[packet] / (60 * 1345.8f);
                view.RacePosition = coordinates ? new Vector2(along, 0) : null;
                float x = Frame(390, pct);
                check(view.Race.Percent == pct, "rewrote live race progress");
                if (i < 0) continue;
                ribbon.Add(x);
                floorX.Add(ink.First(t => t.Art == "mini-floor").A.X);
                if (film && coordinates) Render.Capture(Path.Combine(folder, $"desert-{i:0000}.png"), 1701, 325);
            }
            var steps = ribbon.Zip(ribbon.Skip(1), (a,b) => b-a).ToArray();
            int held = 0, maxHold = 0;
            foreach (var d in steps)
            {
                held = d == 0 ? held + 1 : 0;
                maxHold = Math.Max(held, maxHold);
            }
            File.WriteAllText(Path.Combine(folder, name + ".json"), JsonSerializer.Serialize(new {ribbon, floorX}));
            Console.WriteLine($"{name} {ribbon.Count} frames, {steps.Count(d => d > 0)} moves, largest {steps.Max()}px, hold {maxHold} frames");
            check(steps.Min() >= 0 && steps.Max() <= 1 && maxHold <= 6 && steps.Sum() is > 390 and < 470,
                "three-second updates caused stuttering in the ribbon");
            check(floorX.Zip(floorX.Skip(1)).All(p => p.First - p.Second <= 3), "three-second floor jump");
        }
        Replay(false);
        Replay(true);
        view.RacePosition = null;
        CheckMeasuredTravel(check);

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

    private static void CheckMeasuredTravel(Action<bool, string> check)
    {
        // A three-second HUD, with either frame-rate position samples or a
        // coarser 10 Hz feed. Cover launch at 0%, turns, slowing and sprinting.
        int cases = 0;
        foreach (var (zone, length) in new[] { (389u, 1481.5f), (390u, 1345.8f), (391u, 1551.6f) })
        foreach (int fps in new[] { 30, 60, 144 })
        foreach (int batch in new[] { 1, fps / 10 })
        {
            var motion = new RaceMotion();
            var live = default(GuideRace);
            int frame = 0;
            float actual = 0, shown = 0, raw = 0;
            Vector2 point = default;
            float Draw(Vector2? location, float? progress, bool calm = false, bool held = false)
            {
                live = live.Read(zone, 21, true, true, false, progress, progress == 100);
                double now = ++frame / (double)fps;
                float Read() => motion.Read(now, live, live.Percent / 100, location, calm, held);
                float value = Read();
                check(value == Read(), "two surfaces advanced the same racer twice");
                return value;
            }

            for (int i = 0; i <= 18 * fps; i++)
            {
                float time = i / (float)fps;
                float speed = time < 6 ? 17 : time < 12 ? 10 : 21;
                if (i > 0) actual += speed / (fps * length);
                if (i % batch == 0)
                    point = new Vector2(MathF.Sin(actual * 10), MathF.Cos(actual * 10)) / 10;
                if (i % (3 * fps) == 0) raw = MathF.Round(actual * 255) / 255 * 100;
                float next = Draw(point, raw);
                check(next >= shown && next - shown <= .034f / fps, "position batch jumped or reversed");
                check(Math.Abs(actual - next) < .006f, "lost pace through a bend or a speed change");
                if (i == fps) check(raw == 0 && next > 0, "waited for the first HUD packet at the start");
                shown = next;
            }
            for (int i = 0; i < fps; ++i) shown = Draw(point, raw);
            check(shown == Draw(point, raw) && shown == Draw(point + Vector2.One, raw), "idle or warped racer drifted");
            check(Draw(null, null) == shown && Draw(point, raw, held: true) == shown, "lost data or paused race moved");
            check(Draw(point, raw, calm: true) == raw / 100, "reduced motion retained an estimate");
            for (int i = 0; i < 8 * fps; ++i)
            {
                shown = Draw(new Vector2(i * .015f / fps, 0), raw);
                if (i == 5 * fps) check(shown > raw / 100 + .07f, "paused after one missed packet");
            }
            check(shown <= raw / 100 + .09001f, "unbounded travel with stale HUD");
            for (int i = 0; i < 3 * fps; ++i) shown = Draw(new Vector2(i * .015f / fps, 0), 98);
            check(shown is >= .98f and < 1 && !live.Ended, "announced a finish early");
            check(Draw(point, 100) == 1 && live.Ended, "missed a confirmed finish");
            cases++;
        }
        Console.WriteLine($"Measured travel: {cases} course, refresh rate and sample batching checks.");
    }
}
