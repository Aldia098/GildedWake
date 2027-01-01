using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Saucy;

public unsafe partial class PluginUI
{
    private static void CheckMotion(StarNavigation nav, StarryView view, Samples sample,
        Action<NavItem> page, Action frame, Action<string> click, Action<string> save, Action<bool, string> check,
        Dictionary<string, (Vector2 At, Vector2 Size)> clicks,
        List<(string Art, Vector2 At, Vector2 End, Vector2 Uv)> images,
        List<(string Text, int X, int Y, int Size)> text)
    {
        var io = ImGui.GetIO();
        void Away() { io.AddMousePosEvent(-999, -999); frame(); }
        void PointAt(string id)
        {
            var box = clicks[id];
            var p = box.At + box.Size / 2;
            io.AddMousePosEvent(p.X, p.Y);
        }
        void Hover(string id, string art, bool cabinet = false, bool stationary = false)
        {
            Away();
            var box = clicks[id];
            Vector2 Find() => images.Single(img => img.Art == art &&
                Vector2.Distance((img.At + img.End) / 2, box.At + box.Size / 2) < box.Size.Length() * .55f).At;
            var origin = Find();
            PointAt(id);
            for (int i = 0; i <= 43; i++)
            {
                frame();
                float dy = Find().Y - origin.Y;
                check(clicks[id] == box, "moving click area " + id);
                if (i is 0 or 15 or 27 or 36 or 43)
                {
                    int expected = stationary ? 0 : i == 15 ? -4 : i == 27 ? 1 : 0;
                    if (i != 0 && cabinet) expected -= 4;
                    check(dy == expected, $"{id} frame {i} moved {dy}, expected {expected}");
                }
                if (id == "NearFinerMiner" && i % 3 == 0) save($"Motion-arcade-{i:00}");
            }
            Away();
            for (int i = 0; i < 10; i++) frame();
            check(Find() == origin, "icon stuck after exit " + id);
            view.Calm = true;
            PointAt(id);
            for (int i = 0; i < 16; i++) frame();
            check(Find() == origin, "reduced motion " + id);
            Away();
            view.Calm = false;
        }

        int previous = nav.Area;
        view.Calm = false;
        page(NavItem.Home);
        click("Zonelotto");
        Away();
        var seat = images.Single(img => img.Art == "lotto").At;
        var box = clicks["PlaceJumboCactpot"];
        for (int i = 0; i < 18; i++) frame();
        check(clicks["PlaceJumboCactpot"] == box && seat.X - images.Single(img => img.Art == "lotto").At.X == 6,
            "menu entrance without moving hitboxes");
        check(images.All(img => img.Art != "stage-scratch"), "weekly lottery guide used scratch card");
        save("Lottery-guide");
        var frames = new HashSet<Vector2>();
        for (int i = 0; i < 140; ++i)
        {
            if (i == 12 || i == 84) PointAt("PlaceJumboCactpot");
            if (i == 55 || i == 127) io.AddMousePosEvent(-999, -999);
            frame();
            frames.Add(images.Single(img => img.Art == "stage-lotto").Uv);
            if (i < 132 && i % 4 == 0) save($"Motion-lottery-{i:000}");
        }
        check(frames.Count == 24, "lottery must cycle all 24 animation frames");
        Hover("PlaceJumboCactpot", "lotto");
        Hover("Settings", "gear");
        Hover("Stats", "ledger");
        Hover("Home", "seal");
        click("Menu");
        Hover("EntryOutOnALimb", "axe");
        click("FoldMenu");
        page(NavItem.OutOnALimb);
        Hover("NearFinerMiner", "pick", true);
        page(NavItem.SliceIsRight);
        Hover("NearCliffhanger", "rescue");
        page(NavItem.GateRunner);
        foreach (var id in clicks.Keys.Where(id => id.StartsWith("Choose")).ToArray())
                Hover(id, StarNavigation.Find(Enum.Parse<NavItem>(id[6..])).Art, stationary: true);
        view.Calm = true;
        page(NavItem.MiniCactpot);
        check(images.Any(i => i.Art == "stage-scratch"), "daily scratch image");
        for (int i = 1; i <= 3; i++)
        {
            sample.Numbers["tickets"] = i;
            page(NavItem.JumboCactpot);
            var amount = i switch { 1 => "100–200", 2 => "250–350", _ => "450" };
            check(text.Any(t => t.Text == $"本次 {i} 张 · 预计") && text.Any(t => t.Text == amount + " 金碟币"),
                "ticket total clipped " + i);
            check(images.Any(img => img.Art == "stage-lotto"), "ticket scene");
            if (i != 2) save("Lottery-" + i);
        }
        sample.Numbers.Remove("tickets");
        nav.Area = previous;
        Console.WriteLine("Motion: 24 lottery frames, 1–3 ticket totals, zone entrance, 7 animated targets and fixed checkboxes, fixed hit areas, hold, exit, reduced motion.");
    }
}
