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
    // The paired browser check is preview/src/test-motion.cjs. These are actual ImGui
    // frames with local fixture data. No automation, IPC or real game actions run here.
    private static void CheckEveryPage(StarNavigation nav, StarryView view,
        Samples sample, Action<NavItem> page, Action frame, Action<string> click, Action<bool, string> check,
        Dictionary<string, (Vector2 At, Vector2 Size)> clicks,
        List<(string Art, Vector2 At, Vector2 End, Vector2 Uv)> images,
        Action<int, int, float, bool> resize, Action<float> scroll, List<string> pins, string folder, bool film)
    {
        var io = ImGui.GetIO();
        var targets = new HashSet<string>();
        var hot = new HashSet<string>();
        var panels = new List<object>();
        var moves = new List<object>();
        var scenes = new List<object>();
        string state = "";
        int bows = 0, lifts = 0, still = 0;
        bool background = false;
        view.TraceOverlay = entering =>
        {
            if (entering) targets.Clear();
            background = !entering;
        };
        view.TraceHover = (id, visible, over) =>
        {
            if (visible && !background) targets.Add(id);
            if (over) hot.Add(id);
        };
        void Tick(int delta = 17)
        {
            targets.Clear(); hot.Clear(); background = false;
            io.DeltaTime = delta * .001f;
            frame();
        }
        void Away()
        {
            io.AddMousePosEvent(-999, -999);
            Tick();
        }
        void Load(NavItem key, string suffix = "")
        {
            state = key + suffix;
            page(key);
            Away(); Tick(320);
        }
        void Capture(string key, Vector2 pos, Vector2 size)
        {
            if (film)
                Render.Capture(Path.Combine(folder, key + ".png"), (int)Math.Round(size.X), (int)Math.Round(size.Y),
                    (int)Math.Round(pos.X), (int)Math.Round(pos.Y));
        }
        void TestTarget(string id, string? art = null, bool cabinet = false, bool stationary = false)
        {
            Away();
            check(targets.Contains(id), $"{state}: missing visible target {id}");
            var box = clicks[id];
            var center = box.At + box.Size * .5f;
            Vector2 Find()
            {
                if (art == null) return Vector2.Zero;
                var match = images.Where(t => t.Art == art && Vector2.Distance((t.At + t.End) * .5f, center) < box.Size.Length() * .55f)
                    .OrderBy(t => Vector2.DistanceSquared((t.At + t.End) * .5f, center)).FirstOrDefault();
                check(match.Art == art, $"{state}: missing {art} in {id}");
                return match.At;
            }
            var origin = Find();
            io.AddMousePosEvent(center.X, center.Y);
            Tick();
            check(hot.SetEquals([id]), $"{state}: {id} hover went to [{string.Join(", ", hot)}] at {center}");
            if (id.StartsWith("Place") && Enum.TryParse<NavItem>(id[5..], out var game))
            {
                if (game == NavItem.ChocoboRacing)
                    check(images.Any(x => x.Art.StartsWith("road")), $"{state}: lost the original race for {id}");
                else
                {
                    string expected = "stage-" + StarNavigation.Find(game).Art;
                    var poster = images.Single(x => x.Art.StartsWith("stage-"));
                    var size = poster.End - poster.At;
                    check(poster.Art == expected && Math.Abs(size.Y - size.X * .7f) <= 1.5f,
                        $"{state}: {id} preview {poster.Art} {size}, expected {expected} at 10:7");
                }
            }
            int[]? offsets = null;
            bool take = film && (id == "NearFinerMiner" && state == "OutOnALimb" ||
                id == "NearLeapOfFaith" && state == "SliceIsRight" || id == "ChooseLeapOfFaith" ||
                id is "EntryChocoboBreeding" or "AddMonsterToss" or "PlaceJumboCactpot" && !state.Contains("wide"));
            if (art != null)
            {
                if (stationary) still++; else if (cabinet) lifts++; else bows++;
                int[] times = [0, 80, 155, 240, 324, 450, 575];
                int[] normal = [0, -1, -2, -4, -3, 1, 0];
                int[] extra = [0, -2, -4, -4, -4, -4, -4];
                offsets = new int[times.Length];
                for (int i = 0; i < times.Length; i++)
                {
                    if (i != 0) Tick(times[i] - times[i - 1]);
                    var shift = Find() - origin;
                    int expected = stationary ? 0 : normal[i] + (cabinet ? extra[i] : 0);
                    check(shift == new Vector2(0, expected), $"{state}: {id} {times[i]}ms {shift}, expected {expected}");
                    check(hot.SetEquals([id]) && clicks[id] == box, $"{state}: unstable target {id}");
                    offsets[i] = (int)shift.Y;
                    if (take) Capture($"hover-{id}-{i}", box.At, box.Size);
                }
            }
            Away();
            check(hot.Count == 0, $"{state}: pointer stuck on {id}");
            if (id.StartsWith("Place") && !state.Contains("wide"))
            {
                var area = Areas[nav.Area];
                check(images.Any(x => area.Id == "race" ? x.Art.StartsWith("road") : x.Art == "stage-" + area.Scene),
                    $"{state}: district poster not restored on leaving {id}");
            }
            if (art != null)
            {
                Tick(165);
                check(Find() == origin, $"{state}: {id} failed to return");
                if (take) Capture($"hover-{id}-7", box.At, box.Size);
                view.Calm = true;
                io.AddMousePosEvent(center.X, center.Y); Tick(); Tick(240);
                check(Find() == origin, $"{state}: {id} moved with reduced motion");
                Away(); view.Calm = false;
            }
            moves.Add(new {state, id, art, offsets});
        }

        void Sweep()
        {
            Away();
            var ids = targets.Order().ToArray();
            foreach (string id in ids)
            {
                string? art = id switch { "Home" => "seal", "Stats" => "ledger", "Settings" => "gear", _ => null };
                bool lift = false, fixedArt = false;
                foreach (var prefix in new[] { "Entry", "Choose", "Near", "Add", "Place" })
                {
                    if (!id.StartsWith(prefix) || !Enum.TryParse<NavItem>(id[prefix.Length..], out var item)) continue;
                    bool gate = StarNavigation.Events.Any(e => e.Key == item);
                    lift = prefix == "Near" && (item is NavItem.OutOnALimb or NavItem.FinerMiner or NavItem.CuffACur or
                        NavItem.CrystalTowerStriker or NavItem.MonsterToss or NavItem.MooglesPaw);
                    if (prefix == "Near" && !gate && !lift) continue;
                    art = StarNavigation.Symbol(StarNavigation.Find(item));
                    fixedArt = prefix == "Choose";
                }
                if (id.StartsWith("Palette"))
                {
                    art = "floor" + id[7..];
                    fixedArt = true;
                }
                TestTarget(id, art, lift, fixedArt);
            }
        }
        static int Pose(Vector2 uv) => (int)MathF.Round(uv.X * 6) + 6 * (int)MathF.Round(uv.Y * 4);
        void TestScene(NavItem key, string expected)
        {
            var frames = new HashSet<int>();
            var skyline = new HashSet<int>();
            string art = "stage-" + expected;
            bool hasSky = images.Any(x => x.Art == "promenade");
            for (int i = 0; i < (hasSky ? 48 : 24); ++i)
            {
                Tick(92);
                var img = images.Single(x => x.Art.StartsWith("stage-"));
                int n = Pose(img.Uv);
                check(img.Art == art, $"{state}: {img.Art} instead of {art}");
                check(n == (int)((long)(ImGui.GetTime() * 1000) / 92 % 24), $"{state}: pose timing {n}");
                if (frames.Add(n)) Capture($"{art}-{n:00}", img.At, img.End - img.At);
                if (hasSky) skyline.Add(Pose(images.Single(x => x.Art == "promenade").Uv));
            }
            check(frames.Count == 24 && (!hasSky || skyline.Count == 24), $"{state}: incomplete sequence");
            view.Calm = true;
            Tick(420);
            check(images.Where(x => x.Art == art || x.Art == "promenade").All(x => x.Uv == Vector2.Zero),
                $"{state}: moving poster with animations off");
            view.Calm = false;
            Tick();
            scenes.Add(new {key = key.ToString(), art, frames = frames.Count, sky = skyline.Count});
        }
        view.Calm = false;
        resize(1170, 1800, 1, false);
        foreach (var dest in Samples.Destinations.Where(k => k != NavItem.Home))
        {
            Load(dest);
            TestScene(dest, dest == NavItem.ChocoboRacing ? "bird" : StarNavigation.Find(dest).Art);
            Sweep();
        }
        foreach (var (track, name) in new[] { (1, "bird-coast"), (2, "bird-forest"), (3, "bird-random") })
        {
            view.Race = new GuideRace(track, track == 3, 0, false, false, false);
            Load(NavItem.ChocoboRacing, "-" + name);
            TestScene(NavItem.ChocoboRacing, name);
        }
        Load(NavItem.Cliffhanger, "-colossus");
        click("RescueSite"); Tick(); click("RescueSiteOption1"); Tick();
        TestScene(NavItem.Cliffhanger, "colossus");
        click("RescueSite"); Tick(); click("RescueSiteOption0"); Tick();
        view.Race = default;

        foreach (bool wide in new[] { false, true })
        {
            resize(1170, 1290, 1, wide);
            foreach (var area in Areas)
            {
                nav.Area = Array.FindIndex(Areas, x => x.Id == area.Id);
                Load(NavItem.Home, (wide ? "-wide-" : "-") + area.Id);
                Sweep();
            }
        }
        resize(1170, 1800, 1, false);
        Load(NavItem.Home, "-library");
        click("Menu"); Tick();
        var glow = images.Single(t => t.Art == "glow").Uv;
        Sweep();
        check(images.Single(t => t.Art == "glow").Uv == glow, "library background moved");
        click("FoldMenu"); Tick(); Tick();
        var newGlow = images.Single(t => t.Art == "glow").Uv;
        Tick(150);
        check(images.Single(t => t.Art == "glow").Uv != newGlow, "library background failed to resume");
        pins.AddRange(Areas.SelectMany(zone => zone.Links).Select(x => x.Key.ToString()));
        nav.Area = Array.FindIndex(Areas, x => x.Id == "race");
        Load(NavItem.Home, "-pins"); Sweep();
        state = "Home-pins-library";
        click("Menu"); Tick(); Sweep();
        click("FoldMenu"); pins.Clear();
        Load(NavItem.GateRunner, "-fill"); click("AddFiller"); Tick(); Tick();
        var poster = images.Single(t => t.Art == "stage-gate").Uv;
        Sweep();
        check(images.Single(t => t.Art == "stage-gate").Uv == poster, "poster moved under modal");
        click("AcceptAdd"); Tick(); Tick();
        var newPoster = images.Single(t => t.Art == "stage-gate").Uv;
        Tick(150);
        check(images.Single(t => t.Art == "stage-gate").Uv != newPoster, "poster failed to resume");
        void Expand(string id, string name, string? close = null)
        {
            click(id);
            state = nav.Current + "-" + name;
            Tick(); Tick();
            if (close != null) check(clicks.ContainsKey(close), $"{state} missing {close} after {id} targets: {string.Join(",",targets)}");
            Sweep();
            if (close != null) { click(close); Tick(); Tick(); }
        }
        Load(NavItem.Home);
        Expand("Balance", "log", "DismissSnapshot");
        Load(NavItem.About);
        Expand("MoreCredits", "credits", "MoreCredits");
        Expand("Help", "help", "DismissGuideHelp");
        Load(NavItem.Settings);
        Expand("ResetGuide", "reset", "ResetCancel");
        Load(NavItem.GateRunner);
        Expand("TourSchedule", "schedule", "DismissProgram");
        Expand("ExtraTour", "extras", "ExtraTour");
        Load(NavItem.ChocoboRacing);
        Expand("RaceSettings", "prefs");
        foreach (var (tab, label) in new[] { ("Path", "path"), ("Skills", "skills"), ("Items", "raceItems"), ("More", "more") })
            Expand("Prefs." + tab, "prefs-" + label, "Prefs." + tab);
        click("AcceptPrefs"); Tick();
        Expand("RaceGoal", "goal", "AcceptGoal");
        Expand("BirdDetails", "stats", "DismissAttributes");
        Load(NavItem.ChocoboBreeding);
        Expand("TrainingPrefs", "training", "TrainingPrefs");
        Expand("BirdDetails", "stats", "DismissAttributes");
        click("Mode"); click("ModeOption1"); sample.NeedPair = true; Tick(); Tick();
        Expand("Feather", "color", "DismissColours");
        Expand("CoverLimits", "costs");
        Expand("NameFirst", "firstName");
        click(targets.First(id => id.StartsWith("Word") && uint.TryParse(id[4..], out var n) && n > 0)); Tick(); Tick();
        Expand("NameLast", "secondName", "DismissRegisterName");
        click("CoverLimits"); Tick();
        Expand("SeeForms", "forms", "BackToStable");
        sample.NeedPair = false;
        click("Mode"); click("ModeOption0");
        foreach (var (key, id, label) in new[] {
            (NavItem.KeyboundBrawler, "Typing", "typing"), (NavItem.Mahjong, "Rating", "rating"),
            (NavItem.TripleTriad, "CardExtras", "cardExtras"), (NavItem.Timeline, "TournamentTimes", "tournamentTimes"),
            (NavItem.Deck, "Optimize", "optimize") })
        {
            Load(key);
            Expand(id, label, id);
        }
        foreach (var dest in new[] { NavItem.OutOnALimb, NavItem.FinerMiner, NavItem.CuffACur, NavItem.CrystalTowerStriker,
                     NavItem.MonsterToss, NavItem.MooglesPaw })
        {
            Load(dest);
            Expand("MachineOptions", "machine", "MachineOptions");
        }
        check(lifts == 72 && still == 13 && bows >= 270, $"incomplete targets {lifts} {still} {bows}");

        foreach (var (w, h, scale) in new[] { (560, 640, 1f), (700, 530, 1f), (900, 676, 1f), (1150, 728, 1f),
                 (1170, 1130, 1f), (1400, 880, 1f), (1150, 728, 1.75f), (900, 676, 2f) })
        {
            resize(w, h, scale, false);
            foreach (var key in Samples.Destinations.Where(d => d != NavItem.Home))
            {
                Load(key);
                var t = images.Single(i => i.Art.StartsWith("stage-"));
                var dims = (t.End - t.At) / scale;
                check(Math.Abs(dims.X * .7f - dims.Y) < 1.1f, $"{key}: distorted poster {dims}");
                var sky = images.Any(i => i.Art == "promenade");
                check(w > 700 || !sky, $"{key}: unexpected stacked skyline");
                panels.Add(new {w,h,scale,key = key.ToString(),x = t.At.X / scale,y = t.At.Y / scale, width = dims.X, height = dims.Y, sky, view.SheetSize.Poster, view.SheetSize.Body, view.SheetSize.Space});
                if (view.SheetSize.Poster < view.SheetSize.Body && w > 760)
                {
                    scroll(10000);
                    var moved = images.Single(i => i.Art.StartsWith("stage-"));
                    check(moved.At.Y <= t.At.Y + 1, $"{key}: poster overshoot on scroll");
                }
            }
        }
        var grids = new List<object>();
        foreach (var width in new[] { 375, 400, 401, 531, 532, 580, 581, 625, 626, 700, 701, 740, 741, 839, 840, 900, 901, 920, 921,
                     925, 926, 940, 949, 950, 1024, 1150, 1219, 1220, 1440 })
        {
            resize(width + 20, 1100, 1, false);
            foreach (var (dest, target, art) in new[] { (NavItem.OutOnALimb, "NearOutOnALimb", "axe"),
                         (NavItem.SliceIsRight, "NearLeapOfFaith", "leap") })
            {
                Load(dest);
                var cell = clicks[target];
                var sprite = images.Single(i => i.Art == art && i.At.Y >= cell.At.Y - 1 && i.At.Y < cell.At.Y + cell.Size.Y);
                var delta = sprite.At - cell.At;
                var icon = sprite.End - sprite.At;
                int columns = clicks.Count(item => item.Key.StartsWith("Near") && Math.Abs(item.Value.At.Y - cell.At.Y) < 1);
                grids.Add(new { width, dest = dest.ToString(), columns, w = cell.Size.X, h = cell.Size.Y,
                    x = delta.X, y = delta.Y, icon = icon.X });
            }
        }
        File.WriteAllText(Path.Combine(folder, "motion.json"), JsonSerializer.Serialize(new {scenes, panels, grids, moves, bows, lifts, still}));
        Console.WriteLine($"Motion audit: {scenes.Count} scenes, {panels.Count} layouts, {moves.Count} pointer round trips, {bows} bows, {lifts} held lifts, {still} stationary control images.");
    }
}
