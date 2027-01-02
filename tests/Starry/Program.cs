using System;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Collections.Generic;
using Dalamud.Bindings.ImGui;

namespace Saucy;

public unsafe partial class PluginUI
{
    public static void Main(string[] args)
    {
        var context = ImGui.CreateContext();
        try
        {
            var io = ImGui.GetIO();
            io.DisplaySize = new(2500, 3600); io.DeltaTime = 1f / 60;
            Render.Init(io);
            PixelChecks.Run();
            var style = ImGui.GetStyle();
            style.ItemSpacing = new(7, 5); style.FramePadding = new(6, 4);
            style.WindowPadding = new(10, 9);
            style.ScrollbarSize = 8;
            style.Colors[(int)ImGuiCol.WindowBg] = new(.10f, .083f, .18f, 1f);
            style.Colors[(int)ImGuiCol.FrameBg] = new(.19f, .192f, .278f, 1f);
            style.Colors[(int)ImGuiCol.TitleBgActive] = new(.078f, .082f, .133f, 1f);
            style.Colors[(int)ImGuiCol.TextDisabled] = new(.68f, .8f, .87f, 1f);
            var nav = new StarNavigation();
            var clicks = new Dictionary<string, (Vector2 At, Vector2 Size)>();
            bool recordInk = false, meterDemo = false;
            float adjusted = 0, aboutScroll = 0;
            string? openedSource = null;
            RibbonStatus strip = new(NavItem.Home, "空闲", "");
            int stripMgp = 366786;
            var stripInk = new List<(string Art, Vector2 A, Vector2 B, Vector2 U, Vector2 V)>();
            var ink = new List<(Vector2, Vector2, uint, Vector2, Vector2)>();
            // Non-contiguous IDs catch accidental writes of the index within a page.
            var sourceText = args.Length > 1 ? args[1] : Path.Combine("preview", "src", "fixtures.json");
            using var fixture = System.Text.Json.JsonDocument.Parse(File.ReadAllText(sourceText));
            string[] nameList = [.. fixture.RootElement.GetProperty("names").EnumerateArray().Select(w => w.GetString()!)];
            var nameRows = nameList.Select((text, i) => (Id: (uint)(i * 3 + 71), Text: text)).ToList();
            var chineseRows = nameRows.Where(t => t.Text.Length > 0 && t.Text.All(c => c is >= '\u4e00' and <= '\u9fff')).ToArray();
            nameRows.Insert(8, (3, "Adoré")); nameRows.Insert(79, (4, "混A")); nameRows.Add((5, "アン"));
            bool resizing = false;
            Vector2 measured = default;
            var book = new GuideNameBook();
            string lastPoster = "";
            bool trackIcons = false;
            var sceneArt = new List<(string Art, Vector2 At, Vector2 End, Vector2 Uv)>();
            var view = new StarryView(nav, (art, min, max, color, uvMin, uvMax, grid) =>
            {
                if (art.StartsWith("stage-")) lastPoster = art;
                if (trackIcons || art.StartsWith("stage-") || art.StartsWith("road") || art.StartsWith("breeze") || art.Contains("-flag") || art is "promenade" or "slice" or "runner")
                    sceneArt.Add((art, min, max, uvMin));
                if (recordInk && art == "instruments") ink.Add((min, max, color, uvMin, uvMax));
                if (nav.Minimized || art is "gil" or "mgp") stripInk.Add((art, min, max, uvMin, uvMax));
                Render.Image(art, min, max, color, uvMin, uvMax, grid);
            });
            view.UseSize = Render.UseSize;
            Samples? examples = null;
            float stamina = 38;
            RaceStatus? liveCard = null;
            int[] demoValues = [320, 150, 310, 320, 190];
            string[] demoLabels = ["最高速度", "加速力", "体力", "持久力", "适应力"];
            view.Trace = (id, at, size) => clicks.Add(id, (at, size));
            var pins = new List<string>();
            int width = 1000, height = 1520, palette = 0;
            NavItem current = NavItem.Home;
            bool debug = false, active = false, wide = false;
            bool maxRank = false, pinned = false, dragging = false, raceDesk = false, blocked = false;
            int starts = 0;
            var testRace = new Samples(view);
            var passport = new RacePassport(new GuideBird("橡果棕", "G9   Lv.26", "180羽力级", "429 / 2,700", "可训练 0 次", 429f / 2700, 0x925A1C),
                9, 26, 180, "超级冲刺  ·  陆行鸟康复",
                [.. demoLabels.Select((name, i) => new BirdAttribute(name, "★★★★", demoValues[i], 500))]);
            var mature = passport with
            {
                Bird = new("橡果棕", "G9   Lv.50", "300羽力级", "已满级", "可训练 0 次", 1, 0x925A1C),
                Rank = 50,
                Rating = 300,
                Skills = "超级冲刺  ·  体力消耗降低III",
                Stats = [.. passport.Stats.Select((row, i) => row with { Value = (new[] { 500, 340, 500, 450, 390 })[i] })]
            };
            testRace.LoadStable(fixture.RootElement);
            testRace.Bird = passport; testRace.Words = nameRows;
            float? targetScroll = null;
            float pageScroll = 0, maxScroll = 0, pageEnd = 0, contentWidth = 0, railSpace = 0;
            float uiScale = 1;
            var typeRuns = new List<(string Text, int X, int Y, int Size)>();
            Vector2 windowAt = Vector2.Zero, windowOrigin = Vector2.Zero;
            string? folder = args.Length != 0 ? args[0] : null;
            if (folder != null) Directory.CreateDirectory(folder);
            int count = 0, frames = 0, interactions = 0;
            void Check(bool condition, string msg)
            {
                count++;
                if (!condition) throw new InvalidOperationException(msg);
            }
            bool Enabled(NavItem key) => active && key == NavItem.GateRunner;
            void Frame()
            {
                frames++;
                clicks.Clear(); typeRuns.Clear(); ink.Clear(); stripInk.Clear(); sceneArt.Clear();
                nav.BeginFrame();
                ImGui.NewFrame();
                if (!dragging) ImGui.SetNextWindowPos(windowOrigin);
                view.MoveWindow(pinned);
                if (!resizing) ImGui.SetNextWindowSize(new(width, height));
                PushQuietCorner(uiScale, nav.Minimized);
                ImGui.Begin(nav.Minimized ? "金碟夜航###StarRibbon" : "金碟夜航  ·  GildedWake  ·  离线测试###Star", ImGuiWindowFlags.NoSavedSettings | GuideWindowFlags |
                    (nav.Minimized ? ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoResize : 0));
                using (Render.UseSize(16))
                {
                    if (nav.Minimized) adjusted = view.Ribbon(strip, stripMgp, palette);
                    else
                    {

                        view.Header(maxRank ? 557677 : 330786, 1260, current == NavItem.Home, active, palette, session: examples?.Money, progressPage: () => NavItem.GateRunner);
                        ImGui.BeginChild("###Body" + current, view.PageSpace(current), false,
                            view.PageFlags);
                        if (targetScroll is { } scrollY) { ImGui.SetScrollY(scrollY); targetScroll = null; }
                        pageScroll = ImGui.GetScrollY();
                        maxScroll = ImGui.GetScrollMaxY();
                        contentWidth = ImGui.GetContentRegionAvail().X;
                        var bodyEdge = ImGui.GetWindowPos() + ImGui.GetWindowSize();
                        pageEnd = bodyEdge.Y;
                        railSpace = bodyEdge.X - ImGui.GetWindowDrawList().GetClipRectMax().X;
                        if (current == NavItem.Home)
                        {
                            view.Guide(pins, Enabled, palette, wide, () => maxRank
                                ? new("橡果棕", "G9   Lv.50", "300羽力级", "已满级", "可训练 0 次", 1, 0x925A1C)
                                : new("橡果棕", "G9   Lv.26", "180羽力级", "429 / 2,700", "可训练 0 次", 429f / 2700, 0x925A1C),
                                static id => id switch
                                {
                                    "arcade" => new("游乐机", "6 台", "已加入巡回", "1 / 6"),
                                    "triad" => new("自动选牌", "开启", "已加入巡回", "是"),
                                    "gate" => new("参加活动", "3 项", "空档项目", "2 项"),
                                    "lotto" => new("仙人微彩", "关闭", "每周选号", "随机"),
                                    "mahjong" => new("当前牌桌", "东风战4人亲友桌（不带食断）", "停止条件", "3 次第一名"),
                                    _ => new("项目", "", "状态", "")
                                });
                        }
                        else
                        {
                            view.Detail(current, Enabled, palette);
                            if (liveCard is { } raceCard) view.RunningRace(raceCard);
                            else if (examples != null) examples.Draw(current);
                            else if (current == NavItem.ChocoboRacing && view.Race.InRace)
                            {
                                view.RaceScene();
                                view.LiveMeters(3, view.Race.Percent, stamina);
                                if (meterDemo)
                                {
                                    ImGui.Separator();
                                    view.StatusLine("正在准备区域地图 16%", .16f);
                                    for (int index = 0; index < 5; index++)
                                    {
                                        string stars = width < 430 && index == 1 ? "★★★☆" : width < 430 && index == 4 ? "★★☆☆" : "★★★★";
                                        float span = ImGui.GetContentRegionAvail().X;
                                        view.Attribute(index, new(demoLabels[index], stars, demoValues[index], 500), ImGui.GetCursorScreenPos(), span);
                                        ImGui.Dummy(new(1, view.StatHeight(span / uiScale) * uiScale));
                                    }
                                    if (width >= 355) Check(ImGui.GetContentRegionAvail().Y >= 0, "cropped stat rows at " + width);
                                }
                            }
                            else if (current == NavItem.ChocoboRacing && raceDesk)
                                testRace.Race(passport, () => ++starts, blocked);
                            else if (current == NavItem.About)
                            {
                                view.About(link => openedSource = link);
                                aboutScroll = ImGui.GetScrollMaxX();
                            }
                            else if (current != NavItem.Debug) testRace.Draw(current);
                        }
                        void DrawFooter() => view.GuideFooter("下一场", maxRank ? "空军装甲驾驶员" : "快刀斩魔", maxRank ? "12:58" : "08:08", active);
                        if (current == NavItem.Home && view.InlineFooter) DrawFooter();
                        ImGui.EndChild();
                        if (current == NavItem.Home && !view.InlineFooter) DrawFooter();
                        view.Directory(debug, Enabled, pins);
                    }
                }
                measured = ImGui.GetWindowSize();
                windowAt = ImGui.GetWindowPos();
                ImGui.End();
                PopQuietCorner();
                ImGui.Render();
                foreach (var (id, rect) in clicks)
                {
                    Check(rect.At.X >= windowAt.X - .01f && rect.At.X + rect.Size.X <= windowAt.X + measured.X + .01f && rect.Size.X > 1 && rect.Size.Y > 1,
                        $"out of bounds {width} {id} {rect}");
                }
            }
            void Settle() { Frame(); Frame(); Frame(); }
            void Save(string name)
            {
                if (folder == null || args.Contains("--no-images")) return;
                string path = Path.Combine(folder, name + ".png");
                Render.Capture(path, width, height);
                if (name is not ("native-hall" or "native-hall-2x")) return;

                // Compare stable, flat areas with the approved two-column guide. Click tests
                // alone can pass when an entire visible layer has disappeared. Avoid text,
                // moving sprites and clock data. Negative offsets measure from the far edge.
                using var image = new System.Drawing.Bitmap(path);
                int step = name == "native-hall" ? 1 : 2;
                void Sample(int x, int y, int rgb, string area)
                {
                    var pixel = image.GetPixel((x < 0 ? width : 0) + step * x, (y < 0 ? height : 0) + step * y);
                    Check((pixel.ToArgb() & 0xFFFFFF) == rgb, $"{name} {area} at {x},{y} has color {pixel}");
                }
                foreach (int x in new[] { 11, -12 })
                    foreach (int y in new[] { 11, -12 })
                        Sample(x, y, 0xFFD77C, "gold corner");
                Sample(600, 22, 0x2C254A, "single title bar");
                Sample(-100, (int)(clicks["PlaceChocoboRacing"].At.Y / step) + 14, 0x19152F, "race link background");
                Sample(-140, (int)(clicks["PlaceChocoboBreeding"].At.Y / step) + 34, 0x19152F, "breeding link background");
                Sample(520, -37, 0x2C254A, "event bar");
                Sample(-53, -58, 0xFFD77C, "tour button");
            }
            void Click(string id)
            {
                Settle();
                Check(clicks.ContainsKey(id), "No item " + id);
                var (a, s) = clicks[id]; var center = a + s / 2;
                bool chrome = id is "Menu" or "Home" or "Stats" or "Settings" or "Balance" or "Minimize" or "CloseWindow" or "StopAll";
                if (!chrome && !nav.Library && current != NavItem.Home && !nav.Minimized &&
                    (a.Y + s.Y > height - 27 * uiScale || a.Y < 80 * uiScale))
                {
                    targetScroll = MathF.Max(0, pageScroll + center.Y - height / 2); Settle();
                    center = clicks[id].At + clicks[id].Size / 2;
                }
                Check(center.Y > 0 && center.Y < height, "Outside test window " + id);
                io.AddMousePosEvent(center.X, center.Y); Frame();
                io.AddMouseButtonEvent(0, true); Frame();
                io.AddMouseButtonEvent(0, false); Frame();
                interactions++;
            }
            void TypeCount(string id, char digit)
            {
                Click("Edit" + id);
                io.AddInputCharacter(digit);
                Settle();
                io.AddKeyEvent(ImGuiKey.Enter, true); Frame();
                io.AddKeyEvent(ImGuiKey.Enter, false); Frame();
            }
            void CheckGuide()
            {
                examples = new Samples(view) { Bird = passport, Words = nameRows };
                examples.LoadStable(fixture.RootElement);
                examples.Slots.UnionWith(examples.Entries.Select(entry => entry.Page).OfType<NavItem>());
                view.Race = default(GuideRace).Read(0, 18, false, false, false, null, false);
                active = false; palette = 0; wide = false; maxRank = false; nav.Close(); nav.Minimized = false; pins.Clear();
                io.AddMousePosEvent(-999, -999);
                view.Calm = true;
                var snapshots = new Dictionary<string, Dictionary<string, int[]>>();
                var typography = new Dictionary<string, object>();
                int Logical(float n) => (int)MathF.Round(n / uiScale);
                view.TraceText = (text, p, size) => typeRuns.Add((text, Logical(p.X), Logical(p.Y), Logical(size)));
                var priorDisplay = io.DisplaySize;
                // Keep the 45px browser margins when resizing on the same page, too.
                void FitViewport() => io.DisplaySize = new(width + 90 * uiScale, priorDisplay.Y);
                void Page(NavItem item)
                {
                    FitViewport();
                    current = item;
                    targetScroll = 0;
                    nav.Select(item);
                    io.AddMousePosEvent(-999, -999);
                    Settle();
                }
                if (args.Contains("--statistics"))
                {
                    CheckAccounting(Check);
                    width = 1170; height = 1320;
                    Render.Density = uiScale = 1;
                    bool Has(string label) => typeRuns.Any(t => t.Text.Contains(label));
                    var account = examples.Money;
                    for (int i = 0; i < 13; i++)
                        account.Apply(s => { s.AirForceMGP += 4000; s.AirForceGamesPlayed++; });
                    for (int i = 0; i < 42; i++)
                        account.Apply(s => { s.ChocoboRaceMGP += i < 5 ? 686 : 1009; s.ChocoboRacesRun++; });
                    Check(account.Income == 92763, "fixture total");
                    Page(NavItem.Stats);
                    Check(Has("占总收入 56.1%") && Has("占总收入 43.9%") && Has("全部记录") &&
                        Has("第 1 / 10 页"), "income labels and complete filter");
                    Save("native-statistics-income");
                    account.Apply(s => { s.AirForceMGP += 3800; s.AirForceGamesPlayed++; });
                    account.Apply(s => { s.ChocoboRaceMGP += 1009; s.ChocoboRacesRun++; });
                    account.Activity(Stats.Source.Leap, 3100, 1);
                    account.Activity(Stats.Source.Slice, 4000, 1);
                    account.Activity(Stats.Source.Rescue, 3000, 1);
                    account.Activity(Stats.Source.Wind, 2500, 1);
                    account.Activity(Stats.Source.Mini, -10, 1);
                    account.Activity(Stats.Source.Mini, 180);
                    account.Activity(Stats.Source.Jumbo, -450, 3);
                    // Give the sample statement reproducible local play times.
                    var times = new[] { 0, 54, 68, 240, 1440, 2640, 3840, 4160 };
                    var startTime = DateTime.Today.AddHours(21).AddMinutes(24).AddSeconds(12);
                    for (int i = 0; i < account.Ledger.Count; ++i)
                    {
                        int offset = i < times.Length ? times[i] : times[^1] + 180 * (i - times.Length + 1);
                        account.Ledger[i] = account.Ledger[i] with { Time = startTime.AddSeconds(-offset).ToUniversalTime() };
                    }
                    Settle();
                    Check(Has("营救者") && Has("仙人微彩") && Has("跳跳乐") && Has("仙人彩") && Has("3 张"), "missing activity");
                    Save("native-statistics-mixed");
                    for (int i = 1; i <= 9; i++) { Click("NextMoney"); Settle(); Check(Has($"第 {i + 1} / 10 页"), "page " + i); }
                    Click("NextMoney"); Settle(); Check(Has("第 10 / 10 页"), "end of records");
                    Click("PrevMoney"); Settle(); Check(Has("第 9 / 10 页"), "previous page");
                    Click("MoneyTab"); Click("MoneyTabOption2"); Settle();
                    Check(!clicks.ContainsKey("NextMoney") && Has("共 2 条") && Has("-10 金碟币"), "debit filter");
                    Save("native-statistics-cost");
                    Click("MoneyTab"); Click("MoneyTabOption1"); Settle();
                    Check(Has("第 1 / 10 页") && Has("共 48 条"), "filter must reset page");
                    Click("NextMoney"); Click("Scope"); Click("ScopeOption1"); Settle();
                    Check(Has("累计统计") && !clicks.ContainsKey("NextMoney"), "scope change");
                    Click("Scope"); Click("ScopeOption0"); Settle();
                    Check(Has("第 1 / 10 页"), "scope must reset page");
                    Click("NextMoney"); Click("ResetStats"); Settle();
                    Check(account.Income > 0 && Has("第 2 / 10 页"), "unguarded reset");
                    io.AddKeyEvent(ImGuiKey.ModCtrl, true); Settle(); Click("ResetStats");
                    io.AddKeyEvent(ImGuiKey.ModCtrl, false); Settle();
                    Check(examples.Money.Income == 0 && examples.Life.Income == 340 && !clicks.ContainsKey("NextMoney") &&
                        Has("全部记录"), "reset state");
                    examples.Money = account;
                    foreach (int w in new[] { 490, 720, 1280 })
                    foreach (float density in new[] { 1, 1.75f })
                    {
                        width = (int)(w * density); height = (int)(1010 * density);
                        Render.Density = uiScale = density;
                        Page(NavItem.Stats);
                        Click("NextMoney"); Settle();
                        if (!Has("第 2 / 10 页") || !Has("全部记录"))
                        {
                            Save("ledger-bounds");
                            Console.WriteLine($"Next at {clicks["NextMoney"]}, scroll {pageScroll}, labels {string.Join(" ", typeRuns.Where(t => t.Text.Contains("页") || t.Text.Contains("记录")).Select(t => t.Text))}");
                        }
                        Check(Has("第 2 / 10 页") && Has("全部记录"), $"ledger layout {w} {density}");
                        Click("PrevMoney"); Settle();
                        if (density == 1) Save($"native-statistics-{w}");
                    }
                    Console.WriteLine("Statistics UI: all 10 pages, both filters, scope, guarded reset and 6 layouts passed.");
                    return;
                }
                if (args.Contains("--audit"))
                {
                    trackIcons = true;
                    CheckEveryPage(nav, view, examples, Page, Frame, Click, Check, clicks, sceneArt,
                        (x, y, scale, panoramic) =>
                        {
                            width = (int)(x * scale); height = (int)(y * scale);
                            wide = panoramic; Render.Density = uiScale = scale;
                        }, y => { targetScroll = y; Settle(); }, pins, folder!, args.Contains("--film"));
                    return;
                }
                void Capture(string label)
                {
                    SaveState(label);
                    if (width != 1170 || !label.Contains('-') || Environment.GetEnvironmentVariable("GUIDE_COMPARE") != "1") return;

                    // Resize the actual in-progress dialog in both directions. Never
                    // resample a screenshot or remap click positions after rendering.
                    float scroll = pageScroll;
                    width = 2268; height = 1407;
                    Render.Density = uiScale = 1.75f;
                    FitViewport();
                    Settle();
                    targetScroll = label == "Timeline-tournamentTimes" ? 10000 : scroll * uiScale;
                    SaveState(label);
                    width = 1170; height = 748;
                    Render.Density = uiScale = 1;
                    FitViewport();
                    Settle();
                    targetScroll = scroll;
                    Settle();
                }
                void SaveState(string label)
                {
                    io.AddMousePosEvent(-999, -999);
                    Settle();
                    string key = $"{(int)Math.Round(width / uiScale)}-{label}";
                    typography[key] = typeRuns.Select(t => new { t.Text, t.X, t.Y, t.Size }).ToArray();
                    snapshots[key] = clicks.ToDictionary(pair => pair.Key, pair => new[] {
                        pair.Value.At.X, pair.Value.At.Y, pair.Value.Size.X, pair.Value.Size.Y
                    }.Select(n => (int)Math.Round(n / uiScale)).ToArray());
                    if (width >= 1100 || Environment.GetEnvironmentVariable("GUIDE_NARROW") == "1") Save(key);
                }
                foreach (var (x, y, s) in new[] { (1170, 748, 1f), (2268, 1407, 1.75f), (940, 776, 1f), (770, 790, 1f), (440, 790, 1f), (320, 580, 1f) })
                {
                    width = x; height = y; Render.Density = uiScale = s;
                    foreach (var dest in Samples.Destinations)
                    {
                        Page(dest);
                        Check((maxScroll > 0) == (railSpace > 3), $"{dest} unexpected rail at {x}x{y}");
                        Capture(dest.ToString());
                    }
                }
                // A short page must release the rail on resize, also when the active
                // banner is visible. A long page keeps a usable rail above the resize grip.
                active = true;
                examples.Money.Apply(s => s.ChocoboRaceMGP += 36000);
                foreach (var (x, scale) in new[] { (1170, 1f), (2268, 1.75f) })
                {
                    width = x; Render.Density = uiScale = scale;
                    foreach (var dest in new[] { NavItem.Stats, NavItem.ChocoboBreeding, NavItem.Home })
                    {
                        int small = (int)(430 * scale);
                        height = small; Page(dest);
                        void CheckRail(bool visible)
                        {
                            Check((maxScroll > 0) == visible && (railSpace > 3) == visible,
                                $"{dest} {width}x{height} range={maxScroll}, rail={railSpace}, expected={visible}");
                            Check(pageEnd < height - 24 * scale, $"{dest} body covers corner {pageEnd}/{height}");
                        }
                        CheckRail(true);
                        var tour = dest == NavItem.Home ? clicks["Tour"].At : default;
                        var narrowWidth = contentWidth;
                        targetScroll = 100000; Settle();
                        Check(Math.Abs(maxScroll - pageScroll) < 1, $"{dest} cannot reach bottom at {width}x{height}: {pageScroll} / {maxScroll}");
                        if (dest == NavItem.Home)
                            Check(tour == clicks["Tour"].At && tour.Y >= pageEnd && tour.Y < height,
                                "tour controls moved with or under the scrolling guide");
                        if (scale == 1) Save($"{dest}-scrolled");
                        height = (int)(1440 * scale); Settle();
                        CheckRail(false);
                        Check(pageScroll == 0, $"{dest} stale scroll position");
                        if (dest != NavItem.Home)
                            Check(Math.Abs(narrowWidth - contentWidth) <= 1, $"{dest} shifted {narrowWidth} to {contentWidth}");
                        if (scale == 1 && dest == NavItem.Stats)
                        {
                            height = 896; Settle(); CheckRail(false);
                            Save("Stats-expanded");
                        }
                        height = small; Settle();
                        CheckRail(true);
                    }
                }
                // Keep the same page open between sizes, including pages that
                // expand with available height, at each fixed scale in settings.
                foreach (float scale in new[] { 1f, 1.25f, 1.5f, 1.75f, 2f })
                {
                    width = (int)(1170 * scale); Render.Density = uiScale = scale;
                    foreach (var dest in Samples.Destinations)
                    {
                        height = (int)(365 * scale); Page(dest);
                        float smallRange = maxScroll;
                        Check((maxScroll > 0) == (railSpace > 3), $"{dest} rail mismatch {width}x{height}");
                        height = (int)(1750 * scale); Settle();
                        Check(maxScroll == 0 && railSpace <= 3, $"{dest} forced rail {width}x{height} range={maxScroll} rail={railSpace}");
                        height = (int)(365 * scale); Settle();
                        Check(Math.Abs(maxScroll - smallRange) <= 1 && (maxScroll > 0) == (railSpace > 3),
                            $"{dest} wrong range after resize {smallRange} to {maxScroll} at {width}x{height}");
                    }
                }
                examples.Money = new();
                active = false;
                width = 1170; height = 748; Render.Density = uiScale = 1;
                Check(Samples.Destinations.Order().SequenceEqual(StarIndex.Where(e => e.Key != NavItem.Debug).Select(e => e.Key).Order()), "missing production page");
                trackIcons = true;
                CheckMotion(nav, view, examples, Page, Frame, Click, Save, Check, clicks, sceneArt, typeRuns);
                trackIcons = false;
                Page(NavItem.Home); Click("Menu"); Capture("Home-library"); Click("FoldMenu");
                Click("Balance"); Capture("Home-log"); Click("FullStats");
                Check(nav.Requested == NavItem.Stats && !nav.ToggleTour, "balance must navigate only");
                active = true;
                Click("ShowTask");
                Check(nav.Requested == NavItem.GateRunner && !nav.Stop && !nav.ToggleTour, "progress must not restart a run");
                active = false;
                Page(NavItem.About); Click("Help"); Capture("About-help"); Click("DismissGuideHelp");
                Page(NavItem.GateRunner); Save("native-tour");
                Check(clicks["FillerDrop1"].At.Y + clicks["FillerDrop1"].Size.Y <= height - 6, "tour clipping");
                foreach (var item in StarNavigation.Events)
                {
                    bool wasIncluded = examples.TourSet.Contains(item.Key);
                    Click("Choose" + item.Key);
                    Check(examples.TourSet.Contains(item.Key) != wasIncluded && !nav.ToggleTour && !nav.Requested.HasValue, "tour toggle " + item.Key);
                    Click("Choose" + item.Key);
                    Check(examples.TourSet.Contains(item.Key) == wasIncluded, "tour restore " + item.Key);
                }
                Click("TourSchedule"); Capture("GateRunner-schedule"); Click("FullProgram");
                Check(nav.Requested == NavItem.Timeline, "tour timeline link");
                Click("WaitingTour"); Check(examples.Toggles.Contains("wait") && !nav.ToggleTour, "waiting setting leaks");
                Click("ExtraTour"); Capture("GateRunner-extras"); Click("ExtraTour"); Settle();
                Click("LaunchTour"); Check(nav.ToggleTour && !nav.Requested.HasValue, "start tour");
                examples.OnTour = true; Click("LaunchTour"); Check(nav.ToggleTour && !nav.Requested.HasValue, "stop tour");
                examples.OnTour = false; Settle();
                Check(!clicks.ContainsKey("FillerUp0") && !clicks.ContainsKey("FillerDown1"), "filler limits");
                Click("AddFiller"); Capture("GateRunner-fill"); Click("AddTripleTriad"); Click("AcceptAdd");
                Check(examples.Entries.Count == 3, "adding duplicate");
                height = 1400; Settle();
                var edited = examples.Entries[1];
                Click("FillerEdit1"); TypeCount("FillerCount1", '3');
                Check(examples.Numbers["limit" + edited.Identity.GetHashCode()] == 3, "editing a duplicate's limit");
                Click("FillerDown1"); Settle();
                Check(examples.Entries[2] == edited && clicks.ContainsKey("EditFillerCount2") && !clicks.ContainsKey("EditFillerCount1"),
                    "filler editor moved away from duplicate");
                Click("FillerUp2"); Settle();
                Check(examples.Entries[1] == edited && clicks.ContainsKey("CollectAll1"), "filler move up");
                Click("FillerDrop1"); Settle(); Check(!examples.Entries.Contains(edited) && !clicks.ContainsKey("CollectAll1"), "wrong removal");
                height = 1720;
                foreach (int n in new[] { 320, 515, 577, 821, 905, 1000, 1040, 1300 })
                {
                    width = n; Settle();
                    Check(clicks["LaunchTour"].At.Y < clicks["FillerEdit0"].At.Y, "overlapping tour groups");
                    Check(clicks["FillerDrop1"].At.Y + clicks["FillerDrop1"].Size.Y < height, "narrow tour");
                }
                width = 1170; height = 748;
                var tickets = new JumboCactpot.JumboCactpotSettings
                {
                    NumberMode = JumboCactpot.JumboCactpotNumberMode.Specific,
                    Ticket1Number = "0000", Ticket2Number = "020", Ticket3Number = "", TicketCount = 10
                };
                Check(!tickets.Valid() && tickets.Limit == 3, "partial ticket should not be purchased");
                tickets.Ticket2Number = "0020";
                Check(tickets.Valid() && tickets.TryNumber(0, out var zero) && zero == 0 && tickets.TryNumber(1, out var num) && num == 20, "leading zeroes");
                Check(tickets.TryNumber(2, out var draw) && draw >= 0 && draw <= 9999 && tickets.TryNumber(2, out var again) && again == draw, "random ticket drift");
                tickets.TicketCount = 0;
                Check(tickets.Limit == 1 && !tickets.TryNumber(1, out _), "ticket count bound");
                for (int i = 0; i < 103; i++) examples.Money.Apply(s => s.ChocoboRaceMGP += 13);
                examples.Money.Apply(s => s.Record("训练", -250));
                examples.Money.Record("报名", 0, -50);
                Check(examples.Money.Ledger.Count == 50 && examples.Money.Ledger[0].Gil == -50 &&
                    examples.Money.SpentMgp == 250 && examples.Money.SpentGil == 50 && examples.Money.Income == 1339, "actual income and capped records");
                Page(NavItem.Stats); Click("ReportChocoboRacing"); Capture("Stats-breakdown");
                Click("ResetStats"); Check(examples.Money.Income == 1339, "unguarded reset");
                io.AddKeyEvent(ImGuiKey.ModCtrl, true); Settle(); Click("ResetStats");
                io.AddKeyEvent(ImGuiKey.ModCtrl, false); Settle();
                Check(examples.Money.Income == 0 && examples.Life.Income == 340, "scope reset changed lifetime");
                height = 960; Page(NavItem.Settings);
                Click("GuideScale"); Settle();
                Check(clicks.Keys.Count(id => id.StartsWith("GuideScaleOption")) == 6, "scale list is incomplete");
                Save("Settings-scale"); Click("GuideScaleOption4");
                Check(examples.Last == "175%", "fixed scale was remapped");
                Click("GuideScale"); Click("GuideScaleOption0");
                Check(examples.Last == "跟随卫月", "cannot follow the host");
                height = 748; Settle();
                Click("Palette2"); Check(examples.Palette == 2, "theme selection");
                Click("Layout1"); Check(examples.Wide, "panoramic guide");
                Click("Calm"); Check(!examples.Calm, "motion setting");
                Click("ResetGuide"); Settle(); Check(clicks.ContainsKey("ResetOK"), "reset without confirmation");
                Click("ResetCancel"); Check(examples.Wide, "cancel reset");
                Click("ResetGuide"); Click("ResetOK"); Check(!examples.Wide && examples.Palette == 0, "guide reset");
                Page(NavItem.Timeline);
                Click("FilterCliffhanger"); Check(examples.Hidden.SetEquals([NavItem.Cliffhanger]), "filter affected other event");
                Click("FilterCliffhanger"); Settle();
                var collapsed = view.SheetSize.Poster;
                Click("Later"); Settle(); Check(clicks.ContainsKey("ShowEvent17"), "missing expanded timetable");
                foreach (var (x, y, scale) in new[] { (1170,748,1f), (770,680,1f), (2268,1407,1.75f), (1170,748,1f) })
                {
                    width = x; height = y; Render.Density = uiScale = scale;
                    FitViewport();
                    targetScroll = 0; Settle();
                    var sheet = view.SheetSize;
                    Check(sheet.Poster == sheet.Body && sheet.Poster > collapsed && sheet.Space >= 42,
                        $"schedule did not grow with all 18 rows {x} {sheet}");
                    var filters = clicks["FilterCliffhanger"];
                    var last = clicks["Later"];
                    targetScroll = MathF.Max(0, last.At.Y + last.Size.Y + 104 * scale - height); Settle();
                    var skyline = sceneArt.Single(t => t.Art == "promenade");
                    float bottom = (skyline.End.Y - clicks["Later"].At.Y - clicks["Later"].Size.Y) / scale;
                    Check(bottom is > 0 and < 26 && clicks["FilterCliffhanger"].Size == filters.Size, $"floating timetable skyline {x} {bottom}");
                    if (x != 2268) Save($"Timeline-{x}-expanded");
                }
                Click("Later"); Settle();
                Check(!clicks.ContainsKey("ShowEvent17") && view.SheetSize.Poster == collapsed, "timetable did not shrink");
                Click("ShowEvent0"); Check(nav.Requested == NavItem.SliceIsRight, "schedule destination");
                targetScroll = 0;
                Click("Notify"); Click("Chime"); Settle(); Check(clicks.ContainsKey("ChimeName"), "sound selector");
                Click("Notify"); Click("TournamentTimes"); Settle(); targetScroll = 10000; Capture("Timeline-tournamentTimes");
                var positionBeforeMenu = pageScroll;
                Click("Menu"); Click("FoldMenu"); Settle();
                Check(pageScroll == positionBeforeMenu && clicks.ContainsKey("NextOpen"), $"directory lost scroll {positionBeforeMenu}/{pageScroll} or fold {clicks.ContainsKey("NextOpen")}");
                Click("NextOpen"); Check(nav.Requested == NavItem.OpenTournament, "open tournament link");
                width = 1170; height = 748;
                Page(NavItem.ChocoboRacing);
                Click("RaceSettings"); Capture("ChocoboRacing-prefs");
                foreach (var (tab, label) in new[] { ("Path", "path"), ("Skills", "skills"), ("Items", "raceItems"), ("More", "more") })
                {
                    Click("Prefs." + tab); Capture("ChocoboRacing-" + label);
                    if (tab == "Path")
                    {
                        Click("Dynamic"); Click("UseLanes"); Settle();
                        Check(clicks.ContainsKey("MoreLaneStart") && clicks.ContainsKey("LessPace"), "lane/pace controls missing");
                        Click("Dynamic"); Click("UseLanes");
                    }
                    if (tab == "Items") { Click("Item2.2"); Check(examples.Toggles.Contains("item10"), "use item"); }
                    Click("Prefs." + tab);
                }
                examples.History = "8 场";
                Click("Prefs.More");
                void ReviewClear()
                {
                    Click("ClearLearn"); Settle();
                    io.AddMousePosEvent(500, 430); Settle(); io.AddMouseWheelEvent(0, -6); Settle();
                    Check(clicks.ContainsKey("CancelClear") && clicks.ContainsKey("ConfirmClear"), "history confirmation");
                }
                ReviewClear(); Click("CancelClear");
                Check(examples.History != null, "unexpected race history removal");
                ReviewClear(); Click("ConfirmClear"); Check(examples.History == null, "race history clear");
                Click("Prefs.More");
                Click("AcceptPrefs");
                Click("RaceGoal"); Capture("ChocoboRacing-goal");
                Click("MoreRaceCount"); Check(examples.RaceCount == 6, "race count");
                Click("AcceptGoal");
                Click("BirdDetails"); Capture("ChocoboRacing-stats"); Click("DismissAttributes");
                Check(examples.Last != "start", "settings started a race");
                foreach (var dest in Samples.Destinations.Where(d => ArrivalKey(d) != null))
                {
                    Page(dest);
                    Click("Arrival" + ArrivalKey(dest)); Settle();
                    Check(examples.Toggles.Contains("Arrival" + dest) && examples.Running.Count == 0 && !nav.ToggleTour, "entry started " + dest);
                    Click("Arrival" + ArrivalKey(dest)); Settle();
                    Check(!examples.Toggles.Contains("Arrival" + dest), "entry off " + dest);
                    if (!ArrivalRules.Machine(ArrivalKey(dest)!)) continue;
                    Click("MoreRounds"); Check(examples.Numbers["games" + dest] == 4, "increment " + dest);
                    Click("LessRounds"); Check(examples.Numbers["games" + dest] == 3, "decrement " + dest);
                    Click("Limited"); Settle(); Check(!clicks.ContainsKey("MoreRounds"), "unlimited " + dest);
                    Click("Limited");
                    var beforeSlots = examples.Slots.ToHashSet();
                    Click("Slot");
                    Check(examples.Slots.Contains(dest) != beforeSlots.Contains(dest) && examples.Running.Count == 0, "slot " + dest);
                    Click("Slot"); Check(examples.Slots.SetEquals(beforeSlots), "restore slots " + dest);
                    Click("MachineOptions"); Settle();
                    if (dest == NavItem.CrystalTowerStriker) Capture(dest + "-machine");
                    if (dest is NavItem.OutOnALimb or NavItem.FinerMiner)
                    {
                        Capture(dest + "-machine");
                        Check(clicks["EditStep"].At.Y == clicks["EditBankAfter"].At.Y, "machine fields out of alignment");
                        TypeCount("Step", '4');
                        Check(examples.Numbers["step"] == 4, "direct step entry");
                        Click("DefaultStep"); Check(examples.Last == "reset", "reset machine step");
                        examples.Numbers.Remove("step");
                    }
                    Click("Breaks"); Settle(); Check(clicks.ContainsKey("EditRestTime"), "timed breaks");
                    Click("Breaks"); Click("MachineOptions");
                    Click("Run"); Check(examples.Running.Contains(dest), "start " + dest);
                    Click("Run"); Check(examples.Running.Count == 0, "stop " + dest);
                }
                Page(NavItem.TripleTriad); Click("CardExtras"); Capture("TripleTriad-cardExtras");
                Click("SpareCards"); Check(examples.Toggles.Contains("spare") && examples.Last != "sell", "spares toggled sale");
                Click("PlayCardSound"); Settle(); Check(clicks.ContainsKey("DuelSound"), "sound selector missing");
                Click("CardExtras"); Click("CardGoal"); Click("CardGoalOption2"); Settle();
                Check(clicks.ContainsKey("Missing") && !clicks.ContainsKey("MoreCardGames"), "card target");
                Click("Missing"); Check(examples.Toggles.Contains("missing"), "missing only");
                Click("CardGoal"); Click("CardGoalOption0"); Click("MoreCardGames");
                Check(examples.Numbers["card"] == 4, "card games");
                foreach (var item in CardPages.Skip(1))
                {
                    Page(NavItem.TripleTriad); Click("PlayStyle"); Click("PlayStyleOption" + Array.IndexOf(CardPages, item));
                    Check(nav.Requested == item && examples.Running.Count == 0, "switching " + item);
                    Page(item); Click("Run"); Check(examples.Running.Contains(item), "launch " + item);
                    Click("Run"); Check(examples.Running.Count == 0, "stop " + item);
                }
                Click("ClaimCup"); Check(examples.Last == "prize", "cup prize");
                Page(NavItem.TripleTriad); Click("OpenDeck"); Check(nav.Requested == NavItem.Deck, "missing deck");
                Page(NavItem.Deck); Click("Optimize"); Capture("Deck-optimize");
                TypeCount("Workers", '1'); Check(examples.Numbers["threads"] == 1, "threads");
                Click("Optimize");
                examples.Cache = [new("a", "甲", true, ["测试甲"]), new("b", "乙", false, ["测试乙"])];
                Click("Cachea"); Click("ClearCache"); Click("ConfirmClear"); Check(examples.Cache.Length == 2, "unguarded cache removal");
                Click("KeepCache"); Click("ClearCache"); io.AddKeyEvent(ImGuiKey.ModCtrl, true); Settle(); Click("ConfirmClear");
                io.AddKeyEvent(ImGuiKey.ModCtrl, false); Settle();
                Check(examples.Cache.Single().Id == "b", "cache scope"); Click("ToDuel");
                Check(nav.Requested == NavItem.TripleTriad, "back to duel");
                Page(NavItem.ChocoboBreeding);
                Check(!clicks.ContainsKey("Hereditary") && !clicks.ContainsKey("Learned"), "level-only should not filter skills");
                Click("TrainingPrefs"); Capture("ChocoboBreeding-training"); Click("TrainingPrefs");
                Click("Mode"); Click("ModeOption1"); examples.NeedPair = true;
                Click("Feather"); Capture("ChocoboBreeding-color"); Click("OwnedColour2");
                Check(examples.Colour == 2 && !examples.Review.Approved, "feather selection");
                Click("Hereditary"); Settle();
                Check(typeRuns.Any(t => t.Text == "选择先天技能"), "inheritance dialog");
                Click("OwnedSkill"); Settle();
                Check(!clicks.ContainsKey("Skill29") && clicks.ContainsKey("Skill30"), "only owned skills");
                Click("Skill30"); Click("Learned"); Settle();
                Check(typeRuns.Any(t => t.Text == "选择后天技能"), "learned dialog");
                Click("Skill58"); Settle();
                Check(examples.Inherited == 30 && examples.Learned == 58 && clicks.ContainsKey("ApproveLessons"), "separate slots");
                Check(clicks["Learned"].At.Y + clicks["Learned"].Size.Y <= clicks["ApproveLessons"].At.Y &&
                    clicks["ApproveLessons"].At.Y + clicks["ApproveLessons"].Size.Y <= clicks["AutoTrain"].At.Y,
                    "skill permission belongs directly under the skills, before training");
                Click("PerfectBird"); Settle();
                targetScroll = 0; Capture("ChocoboBreeding-skills");
                Check(typeRuns.Any(t => t.Text.Contains("自动购换技能并购买缺少道具")), "skill permission label");
                examples.Growing = true; Settle();
                targetScroll = 0; Capture("ChocoboBreeding-growth");
                Check(typeRuns.Count(t => t.Text == "预计花费") == 1 && typeRuns.Count(t => t.Text == "41,190 金碟币") == 1 &&
                    !typeRuns.Any(t => t.Text.Contains("遗忘水") || t.Text.Contains("达标后学习") ||
                        t.Text.Contains("4,860") || t.Text.Contains("13,920") || t.Text.Contains("8,910")),
                    "one total without inline itemization, duplicated caps or a second price next to the switch");
                var sampleBill = BreedingBill(9071, 2950, 13920, 35400, [new("后天", Mgp: 1620)]);
                Check(sampleBill.Gil == 9071 && sampleBill.Mgp == 4570 && sampleBill.Details!.Lines[1] is { Label: "补证", Mgp: 2950 },
                    "add only anticipated purchases, never spending caps or the other currency");
                Check(BreedingBill(null, 2950, 13920, 35400, []).Details!.Lines[0] is { Label: "配种", Gil: null } &&
                    BreedingBill(0, 0, 0, 0, [new("后天", Mgp: 0)]).Details!.Lines is [{ Label: "后天", Mgp: 0 }],
                    "a missing pair and a kept bird have different costs");
                examples.BooksInBag = true; Settle();
                Check(typeRuns.Any(t => t.Text == "32,280 金碟币") && typeRuns.Any(t => t.Text == "自动更换后天技能") &&
                    clicks.ContainsKey("ApproveLessons"), "stocked lessons still require skill consent without a purchase");
                Capture("ChocoboBreeding-stocked");
                examples.NeedPair = false;
                examples.Toggles.Add("autoTrain"); Settle();
                Check(typeRuns.Any(t => t.Text == "无需购买") && !typeRuns.Any(t => t.Text.Contains("9,071")),
                    "a kept bird using stored supplies adds no breeding, training or purchase costs");
                examples.NeedPair = true;
                examples.Toggles.Remove("autoTrain");
                examples.BooksInBag = false;
                io.AddMousePosEvent(-999, -999);
                trackIcons = true;
                foreach (var (x, y, scale) in new[] { (320,580,1f), (440,790,1f), (770,790,1f), (940,776,1f),
                    (2268,1407,1.75f), (1170,748,1f) })
                {
                    width = x; height = y; Render.Density = uiScale = scale;
                    FitViewport();
                    targetScroll = 0; Settle();
                    var lessonSwitch = clicks["ApproveLessons"];
                    var trainingSwitch = clicks["AutoTrain"];
                    Check(lessonSwitch.At.X >= 0 && lessonSwitch.At.X + lessonSwitch.Size.X <= width + 1 &&
                        clicks["Learned"].At.Y + clicks["Learned"].Size.Y <= lessonSwitch.At.Y + 1 &&
                        lessonSwitch.At.Y + lessonSwitch.Size.Y < trainingSwitch.At.Y,
                        $"training and spending controls overlap at {x}");
                    targetScroll = Math.Max(0, view.BillTrace.At.Y - height * .52f); Settle();
                    var bill = view.BillTrace;
                    var title = typeRuns.Single(t => t.Text == "预计花费");
                    var price = typeRuns.Single(t => t.Text == "41,190 金碟币");
                    var coins = typeRuns.Single(t => t.Text == "9,071 金币");
                    var coin = sceneArt.Single(a => a.Art == "mgp" && a.At.Y >= bill.At.Y && a.End.Y <= bill.At.Y + bill.Size.Y);
                    Check(Logical(coin.End.X) < title.X && Logical(coin.End.X - coin.At.X) == 20 &&
                        Math.Abs(Logical((coin.At.Y + coin.End.Y) / 2) - title.Y - title.Size / 2f) <= 2,
                        $"one coin before the cost label at {x}");
                    Check(bill.At.Y > clicks["AutoTrain"].At.Y && bill.At.Y + bill.Size.Y <= clicks["ApproveRetire"].At.Y + 1 &&
                        price.X < Logical(width) && (price.X > coins.X || price.Y > coins.Y) &&
                        (x < 770 || Math.Abs(title.Y - price.Y) <= 1), $"summary position at {x}");
                    Check(bill.Hovered == null, "expense breakdown must be hidden initially");
                    if (x is 320 or 770 or 1170 or 2268) Save($"Pair-costs-{x}");
                    io.AddMousePosEvent(bill.At.X + bill.Size.X * .7f, bill.At.Y + bill.Size.Y / 2); Settle();
                    var note = view.BillTrace.Hovered;
                    var popup = view.BillPopup;
                    Check(note != null && new[] { "费用明细", "4,860", "2,430", "1,620", "32,280", "13,920" }
                        .All(part => typeRuns.Any(t => t.Text.Contains(part))) &&
                        typeRuns.Any(t => t.Text.Contains("体力消耗降低III")) && !typeRuns.Any(t => t.Text == "III") &&
                        popup.At.X >= 0 && popup.At.Y >= 0 &&
                        (popup.At.Y + popup.Size.Y < bill.At.Y || popup.At.Y > bill.At.Y + bill.Size.Y) &&
                        popup.At.X + popup.Size.X <= width + 1 && popup.At.Y + popup.Size.Y <= height + 1,
                        $"hover includes each expense at {x}: {popup}");
                    if (x is 320 or 1170 or 2268) Save($"Pair-hover-{x}");
                    io.AddMousePosEvent(bill.At.X, bill.At.Y - 5); Settle();
                    Check(view.BillTrace == bill && !typeRuns.Any(t => t.Text == "费用明细"),
                        "leaving the summary must dismiss the breakdown without moving the form");
                    io.AddMousePosEvent(-999, -999);
                }
                targetScroll = 0; Settle();
                trackIcons = false;
                examples.Growing = false; Settle();
                Click("ApproveLessons"); Check(examples.Toggles.Contains("lesson"), "skill spending consent");
                Click("Mode"); Click("ModeOption2"); Settle();
                Check(!clicks.ContainsKey("Hereditary") && !clicks.ContainsKey("Learned") && !clicks.ContainsKey("ApproveLessons") &&
                    clicks.ContainsKey("PedigreeOptions"), "G9 must ignore saved selection skills");
                targetScroll = 0; Capture("ChocoboBreeding-pedigree");
                Click("Mode"); Click("ModeOption1"); Click("Learned"); Click("FreeSkill"); Settle();
                Check(examples.Learned == 0 && examples.Inherited == 30 && !examples.Toggles.Contains("lesson"), "clear one slot");
                Click("Hereditary"); Click("FreeSkill"); Click("PerfectBird"); Settle();
                Click("CoverLimits"); Capture("ChocoboBreeding-costs");
                Click("NameFirst"); Capture("ChocoboBreeding-firstName"); Click("Word" + chineseRows[0].Id);
                Click("NameLast"); Capture("ChocoboBreeding-secondName"); Click("Word" + chineseRows[2].Id);
                Check(examples.First == chineseRows[0].Id && examples.LastName == chineseRows[2].Id, "name controls");
                Click("CoverLimits"); Click("SeeForms"); Capture("ChocoboBreeding-forms"); Click("BackToStable");
                targetScroll = 100000; Settle();
                foreach (string label in new[] { "56.25%", "50%", "28.13%", "9,071 金币", "本胎达标" })
                    Check(typeRuns.Any(item => item.Text == label), $"missing estimate {label}");
                Check(stripInk.Any(x => x.Art == "mgp") && !typeRuns.Any(t => t.Text.Contains("13,920")), "one forecast without a duplicate cap");
                Save("Pair-forecast");
                examples.RetiringPair = true; examples.Numbers["covers"] = 12;
                examples.Toggles.Add("buy"); Settle(); targetScroll = 100000; Settle();
                foreach (string label in new[] { "素雪白", "橡果棕", "3,480 金币" })
                    Check(typeRuns.Any(item => item.Text == label), $"missing retirement estimate {label}");
                Save("Pair-retirement");
                width = 440; Settle(); targetScroll = 100000; Settle(); Save("Pair-compact");
                width = 1170; examples.RetiringPair = false; examples.Numbers.Remove("covers");
                examples.Toggles.Remove("buy"); Settle();
                Click("StartGoal"); Check(examples.Last != "startPair", "retire without approval");
                Click("ApproveRetire"); Check(examples.Review.Approved, "missing retirement approval");
                Click("PerfectBird"); Settle(); Check(!examples.Review.Approved, "new plan kept approval");
                var review = new RetirementReview();
                var previous = review.Bind("owner-A"); previous.Set!(true);
                var fresh = review.Bind("owner-B"); previous.Set!(true);
                Check(!review.Approved && !fresh.On, "permission transferred or accepted stale callback");
                Click("Mode"); Click("ModeOption2"); Settle();
                Check(clicks.ContainsKey("PedigreeOptions") && !clicks.ContainsKey("CoverLimits") &&
                    clicks.ContainsKey("WaitAtGate"), "pedigree contains goal-only purchase options");
                Click("PedigreeOptions"); Settle();
                Check(clicks.ContainsKey("NameFirst") && clicks.ContainsKey("NameLast"), "pedigree naming");
                Page(NavItem.LeapOfFaith); Click("ClimbStart"); Click("ClimbLeave");
                Check(examples.Toggles.Contains("auto") && examples.Toggles.Contains("leave"), "leap choices");
                Page(NavItem.Cliffhanger); Click("ClimbRetry"); Check(examples.Toggles.Contains("retry"), "retry setting");
                examples.ActiveClimb = true; Settle(); Click("TakeOver"); Check(examples.Last == "manual", "manual rescue");
                Page(NavItem.LeapOfFaith); Click("Trophies"); Capture("LeapOfFaith-inside"); Click("StopClimb");
                Check(!examples.ActiveClimb, "manual stop");
                Page(NavItem.Mahjong); Click("Rating"); Capture("Mahjong-rating"); Click("ResetRating");
                Page(NavItem.KeyboundBrawler); Click("Typing"); Capture("KeyboundBrawler-typing"); Click("TypingQueue"); Settle();
                Check(!clicks.ContainsKey("MoreTypingRounds") && !clicks.ContainsKey("MoreRequeueDelay"), "single match settings");
                Page(NavItem.JumboCactpot); Click("MoreTickets"); Click("MoreTickets"); Click("MoreTickets");
                Check(examples.Numbers["tickets"] == 3, "weekly ticket bound"); Click("Roll"); Check(examples.Last == "rolled", "roll");
                Check(examples.Running.Count == 0 && !nav.ToggleTour, "edit started run");
                view.TraceText = null;
                io.DisplaySize = priorDisplay;
                if (folder != null)
                {
                    File.WriteAllText(Path.Combine(folder, "pages.json"), System.Text.Json.JsonSerializer.Serialize(snapshots));
                    File.WriteAllText(Path.Combine(folder, "type.json"), System.Text.Json.JsonSerializer.Serialize(typography));
                }
                Console.WriteLine($"Evening: {Samples.Destinations.Length} real destinations, {snapshots.Count} page states, {interactions} clicks, {count} checks.");
            }
            if (args.Contains("--gauge-layout"))
            {
                current = NavItem.ChocoboRacing;
                nav.Select(current);
                view.Calm = false;
                recordInk = true;
                int checks = 0;
                foreach (var logical in new[] { 1250, 400, 510, 750, 790, 900, 1025, 1170 })
                foreach (var scale in new[] { 1.75f, 1, 1.25f, 1.5f, 2 })
                foreach (var pct in new float[] { 91, 0, .1f, 1, 14, 15, 30, 31, 58, 99.9f, 100 })
                {
                    width = (int)(logical * scale);
                    height = (int)(850 * scale);
                    Render.Density = uiScale = scale;
                    float energy = pct == 91 ? 0 : 100 - pct;
                    view.Race = default(GuideRace).Read(390, 18, true, true, false, pct, pct >= 100);
                    liveCard = new RaceStatus("比赛中", "荒野大道　·　本场 300羽力级　·　评分 300",
                        "由机遇任务安排比赛", null, new("RaceOwner", "巡回安排", () => { }), 4, energy);
                    Settle();
                    var left = clicks["RaceSettings"].At.X;
                    var right = clicks["RaceOwner"].At.X + clicks["RaceOwner"].Size.X;
                    var caps = ink.Where(i => i.Item4.X == 960 / 1024f && i.Item4.Y == 0).ToArray();
                    var tails = ink.Where(i => i.Item4.X == 966 / 1024f && i.Item4.Y == 0).ToArray();
                    if (checks == 0)
                    {
                        Save("meters-91");
                        Console.WriteLine($"Goal {left}-{right}; bars {string.Join(", ", caps.Zip(tails).Select(a => $"{a.First.Item1.X}-{a.Second.Item2.X}"))}");
                    }
                    Check(caps.Length == 2 && tails.Length == 2, $"missing meter at {logical} x{scale}");
                    for (int row = 0; row < 2; ++row)
                    {
                        Check(Math.Abs(caps[row].Item1.X - left) <= 1 && Math.Abs(tails[row].Item2.X - right) <= 1,
                            $"meter {row} outside {left}..{right} at {logical} x{scale}");
                    }
                    Check(caps[1].Item1.Y > caps[0].Item2.Y && tails[1].Item2.Y < clicks["RaceSettings"].At.Y,
                        "overlapping live rows");
                    checks++;
                }
                Console.WriteLine($"Race meter layout: {checks} in-panel progress and stamina pairs.");
                return;
            }
            if (args.Contains("--travel"))
            {
                nav.Minimized = true;
                CheckRaceMotion(view, (x, y, scale) =>
                {
                    width = x; height = y; Render.Density = uiScale = scale;
                }, state => { strip = state; Frame(); }, stripInk, Check, folder!, args.Contains("--film"));
                return;
            }
            if (args.Contains("--surfaces"))
            {
                trackIcons = true;
                io.DisplaySize = new(4080, 2800);
                Render.Density = uiScale = 1.75f;
                width = 2185; height = 1472; active = true;
                nav.Area = Array.FindIndex(Areas, z => z.Id == "gate");
                void Still(string name, int pose)
                {
                    Settle();
                    for (int i = 0; i < 150 && (int)(ImGui.GetTime() * 1000) / 92 % 24 != pose; i++) Frame();
                    var uv = StarryView.UV(pose).Item1;
                    Check(sceneArt.Any(layer => layer.Art is "glow" or "glow-wide" or "mini-night" or "mini-sky" or "breeze0"
                                      && layer.Uv == uv), "missing animation frame: " + name);
                    if (name.StartsWith("Fire-"))
                    {
                        Render.Capture(Path.Combine(folder!, name + ".png"), 248, 174, 348, 251);
                        Render.Capture(Path.Combine(folder!, "Lights-" + name[5..] + ".png"), 248, 174, 1218, 251);
                    }
                    else Save(name);
                }
                bool motion = args.Contains("--motion");
                if (motion)
                    for (int i = 0; i < 24; i++) Still($"Fire-{i:00}", i);
                Still("Map-02", 2);
                Still("Map-14", 14);
                Still("Map-20", 20);
                wide = true; Still("Panorama-02", 2);
                wide = false; nav.Area = Array.FindIndex(Areas, z => z.Id == "lotto");
                Still("Lotto-11", 11);
                nav.ShowLibrary(); Settle(); Save("Menu-live");
                active = false; Settle(); Save("Menu-idle");
                nav.Close(); nav.Minimized = true; width = 1708; height = 326;
                strip = new(NavItem.Home, "空闲", "");
                if (motion)
                    for (int i = 0; i < 24; i++) Still($"Mini-{i:00}", i);
                else { Still("Mini-02", 2); Still("Mini-13", 13); }
                strip = new(NavItem.GateRunner, "机遇任务间隙", "");
                Still("Tour-02", 2);
                strip = new(NavItem.ChocoboRacing, "恬静小路", "18%", .18f, Place: 6, Stamina: 83f);
                Still("Race-02", 2);
                strip = new(NavItem.LeapOfFaith, "暂时手动接管", "15 / 29 跳", .54f, "奖牌 7");
                Still("Jump-02", 2);
                width = 720; height = (int)MathF.Round(StarryView.RibbonSize(width / uiScale, 1920).Y * uiScale); Still("Jump-narrow", 2);
                width = 490; height = (int)MathF.Round(StarryView.RibbonSize(width / uiScale, 1920).Y * uiScale); Still("Jump-small", 2);
                Console.WriteLine("Captured framed surfaces and panel states" + (motion ? " with 24 animation poses." : "."));
                return;
            }
            if (args.Contains("--pages") || args.Contains("--audit") || args.Contains("--statistics")) { CheckGuide(); return; }
            Check(StarIndex.Select(x => x.Key).Order().SequenceEqual(Enum.GetValues<NavItem>().Order()), "mismatch between nav and UI");
            Check(StarIndex.Count(x => StarNavigation.Match(x, "", false)) == 28, "28 visible routes");
            Check(StarIndex.Count(x => StarNavigation.Match(x, "矿脉掘金", false)) == 1, "legacy alias");
            Check(!StarNavigation.Match(StarNavigation.Find(NavItem.Debug), "", false), "debug leak");
            Check(StarNavigation.Match(StarNavigation.Find(NavItem.Debug), "", true), "debug unreachable");
            foreach (var route in StarIndex)
            {
                nav.Select(route.Key);
                Check(nav.Current == route.Key && !nav.ToggleTour && !nav.Stop, "independent route " + route.Key);
            }
            nav.Select(NavItem.Home);
            Check(Areas.SelectMany(x => x.Links).Select(x => x.Key).Distinct().Count() == 24, "map links");
            foreach (var zone in Areas)
            {
                Click("Zone" + zone.Id);
                Check(Areas[nav.Area] == zone && !nav.Requested.HasValue && !nav.ToggleTour && !nav.Stop, "wrong area " + zone.Id);
                foreach (var link in zone.Links)
                {
                    Click("Place" + link.Key);
                    Check(nav.Requested == link.Key && !nav.ToggleTour && !nav.Stop && !nav.PinsChanged, "map route " + link.Key);
                    Check(StarNavigation.AreaOf(link.Key) == nav.Area, "wrong return area for " + link.Key);
                }
            }
            Click("Plan"); Check(nav.Requested == NavItem.GateRunner && !nav.ToggleTour, "plan");
            Click("Schedule"); Check(nav.Requested == NavItem.Timeline && !nav.ToggleTour, "schedule");
            Click("Tour"); Check(nav.ToggleTour && nav.Requested == null, "tour");
            active = true;
            Click("Tour"); Check(nav.ToggleTour && !nav.Stop, "stop tour");
            Click("StopAll"); Check(nav.Stop && !nav.ToggleTour, "stop all");
            active = false;
            pins.AddRange(["race", "mahjong", "Home", "Settings", "invalid", "123"]);
            Settle();
            Check(!clicks.ContainsKey("Favorite") && !clicks.Keys.Any(x => x.StartsWith("HomePin")), "old area pins");
            var children = Areas.SelectMany(x => x.Links).Select(x => x.Key).ToList();
            foreach (var zone in Areas)
            {
                Click("Zone" + zone.Id);
                foreach (var link in zone.Links)
                {
                    Click("MapStar" + link.Key);
                    Check(pins.Last() == link.Key.ToString() && nav.PinsChanged && !nav.Requested.HasValue && !nav.ToggleTour && !nav.Stop, "map pin " + link.Key);
                    var rect = clicks["Place" + link.Key];
                    Check(rect.At.X + rect.Size.X <= clicks["MapStar" + link.Key].At.X + .01f, "overlap in map");
                }
            }
            Check(pins.SequenceEqual(children.Select(key => key.ToString())), "wrong submenus");
            foreach (var key in children)
            {
                Click("HomePin" + key);
                Check(nav.Requested == key && !nav.ToggleTour && !nav.Stop && !nav.PinsChanged, "home direct " + key);
            }
            Click("Menu"); Check(nav.Library, "open library");
            foreach (var key in children)
            {
                Click("Pinned" + key);
                Check(nav.Requested == key && !nav.ToggleTour && !nav.Stop && !nav.PinsChanged, "menu direct " + key);
                Click("MenuStar" + key);
                Check(!pins.Contains(key.ToString()) && nav.PinsChanged && !nav.Requested.HasValue && !nav.ToggleTour && !nav.Stop, "menu unpin " + key);
                var rect = clicks["Entry" + key];
                Check(rect.At.X + rect.Size.X <= clicks["MenuStar" + key].At.X + .01f, "overlap in directory");
            }
            Check(!pins.Any(), "stars do not clear");
            Check(!clicks.Keys.Any(k => k.StartsWith("Quick")) && clicks.Keys.Count(k => k.StartsWith("MenuStar")) == 24, "navigation only");
            active = true; nav.Query = "培养"; Settle();
            Click("MenuStarChocoboBreeding");
            Check(nav.Query == "培养" && pins.SequenceEqual(new[] { "ChocoboBreeding" }) && nav.PinsChanged && !nav.Requested.HasValue && !nav.ToggleTour && !nav.Stop, "search pin while active");
            nav.Close(); Click("Zonerace"); Click("MapStarChocoboBreeding"); Check(pins.Count == 0 && nav.PinsChanged, "map unpin");
            active = false; Click("Menu");
            foreach (var item in StarIndex.Where(x => x.Key != NavItem.Debug))
            {
                Click("Entry" + item.Key);
                Check(nav.Requested == item.Key && !nav.ToggleTour && !nav.Stop && !nav.PinsChanged, "route " + item.Key);
            }
            Console.WriteLine("Menu: 24 submenu stars, 48 direct visits and 28 navigation-only entries passed.");
            debug = true; Click("EntryDebug"); Check(nav.Requested == NavItem.Debug, "debug route"); debug = false;
            nav.Query = "重击水晶塔"; Settle();
            Check(clicks.ContainsKey("EntryCrystalTowerStriker") && clicks.Keys.Count(k => k.StartsWith("Entry")) == 1, "alias filter");
            nav.Close();
            foreach (var item in StarIndex)
            {
                nav.Select(item.Key); current = nav.Current;
                Check(current == item.Key, "lost leaf " + item.Key);
                Settle();
                if (current != NavItem.Home)
                {
                    Click("Back");
                    Check(nav.Requested == NavItem.Home && !nav.Stop && !nav.ToggleTour, "back " + item.Key);
                }
                if (item.Group == "机遇任务")
                {
                    Click("SingleEvents");
                    Check(nav.Requested == nav.LastEvent && !nav.Stop && !nav.ToggleTour, "event shortcut");
                }
                foreach (var sibling in StarNavigation.Nearby(current))
                {
                    Click("Near" + sibling.Key);
                    Check(nav.Requested == sibling.Key && !nav.ToggleTour && !nav.Stop, "sibling " + sibling.Key);
                }
            }
            // A listener has its own switch, not a second navigation/queue command.
            var supported = Enum.GetValues<NavItem>().Where(x => ArrivalKey(x) != null).ToArray();
            Check(supported.Length == 16 && supported.Select(ArrivalKey).Distinct().Count() == 16, "manual entry routes");
            Check(ArrivalKey(NavItem.ChocoboBreeding) == null && ArrivalKey(NavItem.GateRunner) == null &&
                  ArrivalKey(NavItem.ChocoboRacing) == null && ArrivalKey(NavItem.Deck) == null, "automatic jobs cannot be armed");
            var enabledBefore = new List<string> { ModuleNames.AirForceOne, ModuleNames.SliceIsRight, ModuleNames.Mahjong };
            var planned = ArrivalRules.InitialTour(null, enabledBefore, true, false);
            enabledBefore.Remove(ModuleNames.AirForceOne);
            Check(planned.SetEquals([ModuleNames.SliceIsRight, ModuleNames.AirForceOne]), "migration mixed local switches into tour");
            Check(ArrivalRules.InitialTour(null, enabledBefore, false, false).Count == 0, "hint-only became a scheduled GATE");
            planned.Clear();
            Check(ArrivalRules.InitialTour(planned, enabledBefore, true, true).Count == 0 && enabledBefore.Contains(ModuleNames.SliceIsRight), "empty tour reset");
            var entryLatch = new ArrivalLatch();
            Check(!entryLatch.Take(false, true, false) && !entryLatch.Take(true, false, false), "nothing to do outside");
            Check(entryLatch.Take(true, true, false) && !entryLatch.Take(true, true, false), "repeated start");
            Check(!entryLatch.Take(false, true, false) && !entryLatch.Take(true, true, true) && !entryLatch.Take(true, true, false), "stole tour after stop");
            Check(!entryLatch.Take(false, true, false) && entryLatch.Take(true, true, false), "next match");
            Check(!ArrivalRules.MatchesMachine(false, false, false, true, false), "walking by a cabinet");
            Check(!ArrivalRules.MatchesMachine(false, true, false, false, false), "ambiguous shared UI");
            Check(!ArrivalRules.MatchesMachine(false, false, true, false, false), "NPC menu");
            Check(!ArrivalRules.MatchesMachine(false, false, true, true, true), "another round");
            Check(ArrivalRules.MatchesMachine(true, false, false, false, false) && ArrivalRules.MatchesMachine(false, true, false, true, false) &&
                  ArrivalRules.MatchesMachine(false, false, true, true, false), "exact entry");
            nav.Close(); active = false;
            height = 1240;
            foreach (var n in new[] { 320, 610, 1000 })
            {
                width = n;
                foreach (var item in supported)
                {
                    current = item;
                    string control = "Arrival" + ArrivalKey(item);
                    Click(control); Settle();
                    Check(testRace.Toggles.Contains("Arrival" + item) && !nav.ToggleTour && !nav.Stop && nav.Requested == null, "arm without running " + item);
                    Click(control); Settle();
                    Check(!testRace.Toggles.Contains("Arrival" + item) && !nav.ToggleTour && !nav.Stop && nav.Requested == null, "independent off " + item);
                }
            }
            Console.WriteLine("Arrival switches: 16 activities, 3 widths, independent on/off, itinerary migration and wrong machine checks passed.");
            width = 1160; height = 497; current = NavItem.SliceIsRight; testRace.Toggles.Add("Arrival" + current);
            io.AddMousePosEvent(-90, -90); Settle(); Save("native-arrival");
            testRace.Toggles.Remove("Arrival" + current);
            Check(new GuideBill(NavItem.SliceIsRight, 31).Countdown == "00:31", "under one minute");
            Check(new GuideBill(NavItem.SliceIsRight, 3599).Countdown == "59:59", "under an hour");
            Check(new GuideBill(NavItem.SliceIsRight, 3600).Countdown == "1:00:00", "hour boundary");
            Check(new GuideBill(NavItem.SliceIsRight, 7200).Countdown == "2:00:00", "forecast limit");
            current = NavItem.About;
            foreach (int w in new[] { 280, 320, 355, 510, 810, 920, 1160, 1440 })
            {
                width = w; height = 820; Settle();
                Check(clicks.ContainsKey("CreditSaucy") && clicks.ContainsKey("CreditSirenBox"), "missing source credits");
                Check(aboutScroll < 1, $"about horizontal scroll at {width}: {aboutScroll}");
                if (w == 355) Save("native-about-slim");
                if (w == 1160) Save("native-about");
            }
            Check(openedSource == null, "credits link opened without a click");
            Click("CreditSaucy"); Check(openedSource == "https://github.com/PunishXIV/Saucy", "Saucy link");
            Click("CreditSirenBox"); Check(openedSource == "https://github.com/extrant/SirenBox", "SirenBox link");
            height = 1120; Click("MoreCredits"); Settle();
            Check(clicks.Keys.Count(x => x.StartsWith("Credit")) == 17, "expanded project credits");
            Click("MoreCredits"); Settle(); Check(clicks.Keys.Count(x => x.StartsWith("Credit")) == 2, "collapsed project credits");
            Console.WriteLine("About: eight widths, seventeen credits, open and collapse passed.");
            testRace.EmptyForecast = false;
            current = NavItem.GateRunner;
            foreach (int w in new[] { 450, 810, 900, 1030, 1160, 1440 })
                foreach (int h in new[] { 388, 520, 740, 931 })
                {
                    width = w; height = h; Settle();
                    var art = sceneArt.First(a => a.Art == "stage-gate");
                    var drawn = art.End - art.At;
                    Check(MathF.Abs(drawn.Y - drawn.X * .7f) < 1.1f, "squashed gate at " + w + " x " + h);
                    Check(art.End.Y <= height && art.At.X >= 0 && art.End.X <= width, "cropped gate");
                    var city = sceneArt.FirstOrDefault(a => a.Art == "promenade");
                    var stamp = sceneArt.FirstOrDefault(a => a.Art == "slice" && a.At.X < art.End.X);
                    if (w >= 900 && h >= 740)
                    {
                        Check(stamp.Art != null, $"no tour forecast at {w} x {h}");
                        Check(stamp.At.Y > art.End.Y && stamp.End.X < art.End.X, "ticket obscures animation");
                        float space = clicks["LaunchTour"].At.Y + clicks["LaunchTour"].Size.Y - stamp.End.Y;
                        if (space > 46) Check(city.Art != null, $"missing skyline {w} x {h} free {space}");
                        if (city.Art == null) continue;
                        Check(city.End.Y <= clicks["LaunchTour"].At.Y + clicks["LaunchTour"].Size.Y + 32 && city.End.X < width * .32f, "print outside column");
                        Check(MathF.Abs(city.End.Y - city.At.Y - 2 * (city.End.X - city.At.X)) < 1, "skyline stretched");
                    }
                    if (w <= 740) Check(city.Art == null && stamp.At.Y >= art.End.Y, "compact poster should keep a separate forecast");
                }
            width = 1080; height = 745; view.Calm = true; Click("ExtraTour"); Settle();
            Check(sceneArt.Single(a => a.Art == "promenade").Uv == Vector2.Zero, "calm mode");
            Save("native-poster"); Click("ExtraTour");
            width = 1080; height = 745;
            testRace.EmptyForecast = true; Settle();
            Check(!sceneArt.Any(a => a.Art == "slice" && a.At.X < width * .3f), "empty plan kept old event icon");
            view.Calm = false;
            Console.WriteLine("Posters: 24 panel sizes, uncut art, forecast, empty plan, reduced motion and native skyline passed.");
            current = NavItem.Home;
            height = 3200;
            foreach (bool useWide in new[] { false, true })
                foreach (var n in new[] { 280, 320, 380, 480, 620, 768, 820, 985, 1400 })
                {
                    width = n; active = true; wide = useWide; Settle();
                    foreach (var area in Areas)
                    {
                        Click("Zone" + area.Id);
                        Check(Areas[nav.Area] == area && nav.Requested == null && !nav.ToggleTour, "cannot select " + area.Id + " width " + n);
                        Settle();
                        Check(clicks.Keys.Count(x => x.StartsWith("Zone")) == 7, "missing areas " + n);
                        Check(clicks.Keys.Count(x => x.StartsWith("Place")) == area.Links.Length, "missing place " + n);
                        Check(clicks.Keys.Count(x => x.StartsWith("MapStar")) == area.Links.Length, "missing map star " + n);
                        foreach (var link in area.Links)
                        {
                            Click("Place" + link.Key);
                            Check(nav.Requested == link.Key && !nav.ToggleTour && !nav.Stop, "width " + n + " route " + link.Key);
                        }
                    }
                    nav.ShowLibrary(); Settle();
                    Check(clicks.Keys.Count(x => x.StartsWith("Entry")) == 28, "missing items " + n);
                    Check(clicks.Keys.Count(x => x.StartsWith("MenuStar")) == 24, "missing menu stars " + n);
                    nav.Close();
                }
            // Make sure a map label near the bottom of a landmark is also clickable.
            active = false; width = 1186; height = 746;
            foreach (bool variant in new[] { false, true })
                foreach (var area in variant ? WideAreas : Areas)
                {
                    wide = variant;
                    Settle();
                    var (at, dim) = clicks["Zone" + area.Id];
                    io.AddMousePosEvent(at.X + dim.X / 2, at.Y + (area.Base - area.Y + area.Ry) * dim.Y / (2 * area.Ry)); Frame();
                    io.AddMouseButtonEvent(0, true); Frame(); io.AddMouseButtonEvent(0, false); Frame();
                    interactions++;
                    Check(Areas[nav.Area].Id == area.Id && !nav.Requested.HasValue && !nav.ToggleTour, "label " + area.Id);
                }
            active = false; width = 1186; height = 746; nav.Area = 0; wide = false;
            io.AddMousePosEvent(-999, -999);
            Settle(); Save("native-hall");
            Check(clicks["Tour"].At.Y + clicks["Tour"].Size.Y < height, "footer clipped");
            // Compare the confirmed 1186 x 746 layout with a high-DPI window like a game client.
            void CheckWindowKeys(bool mini)
            {
                var left = clicks[mini ? "Restore" : "Minimize"];
                var right = clicks["CloseWindow"];
                Check(left.At.Y == right.At.Y && left.Size == right.Size && left.At.X + left.Size.X < right.At.X,
                      "overlapping or uneven window keys");
                foreach (var key in new[] { left, right })
                {
                    var (lo, hi) = Render.WindowInk(key.At, key.Size);
                    var centre = key.At + key.Size / 2;
                    // The underline in the original guide sits four logical pixels below centre.
                    if (key == left && !mini) centre.Y += 4 * uiScale;
                    Vector2 delta = Vector2.Abs((lo + hi) / 2 - centre);
                    Check(lo == Vector2.Round(lo) && hi == Vector2.Round(hi) && delta.X <= .51f && delta.Y <= .51f &&
                          hi.X > lo.X && hi.Y > lo.Y && lo.X > key.At.X && lo.Y > key.At.Y &&
                          hi.X < key.At.X + key.Size.X && hi.Y < key.At.Y + key.Size.Y,
                          $"off-centre {(mini ? "mini" : "normal")} key {key}, ink {lo}..{hi}, delta {delta} at {uiScale}");
                }
            }
            void CheckChrome()
            {
                CheckWindowKeys(false);
                Check(GuideWindowFlags.HasFlag(ImGuiWindowFlags.NoTitleBar), "duplicate host title");
                string[] controls = ["Home", "Menu", "Stats", "Settings", "Minimize", "CloseWindow"];
                float right = 0;
                foreach (string id in controls)
                {
                    var target = clicks[id];
                    Check(target.At.X >= right && target.At.Y >= 9 * uiScale &&
                          target.At.Y + target.Size.Y <= 70 * uiScale + 2, "header collision " + id);
                    right = target.At.X + target.Size.X;
                }
                Check(clicks["Menu"].At.X > width * .6f, "menu displaced to left of balance");
                Check(clicks["Tour"].At.Y + clicks["Tour"].Size.Y < height, "activity strip clipped");
                var training = clicks["PlaceChocoboBreeding"];
                var track = clicks["PlaceChocoboRacing"];
                Check(training.At.Y + training.Size.Y <= clicks["Tour"].At.Y, "race links cropped");
                Check(clicks["Zonerace"].At.X + clicks["Zonerace"].Size.X < clicks["PlaceChocoboRacing"].At.X, "map covers card");
                var start = sceneArt.Single(a => a.Art.StartsWith("start-flag"));
                var finish = sceneArt.Single(a => a.Art.StartsWith("finish-flag"));
                var runner = sceneArt.Single(a => a.Art == "runner");
                Check(start.End.X + (runner.End.X - runner.At.X) < finish.At.X, "race flags crowd the runner");
                var center = training.At + training.Size / 2;
                io.AddMousePosEvent(center.X, center.Y); Settle();
                var stable = sceneArt.Single(a => a.Art == "stage-egg");
                var size = stable.End - stable.At;
                Check(size.X >= (finish.End.X - start.At.X) * .97f && Math.Abs(size.Y - size.X * .7f) <= 1,
                      $"stable preview does not fill the column at {uiScale}x: {size}");
                Check(clicks["PlaceChocoboBreeding"] == training && clicks["PlaceChocoboRacing"] == track &&
                      stable.End.Y < track.At.Y, "changing the preview displaced the race links");
                if (uiScale == 1.75f && width == 2048) Save("native-hall-stable-175");
                io.AddMousePosEvent(-999, -999); Settle();
            }
            CheckChrome();
            maxRank = true; view.Race = default(GuideRace).Read(0, 21, false, false, false, null, false);
            foreach (float scale in new[] { 1.25f, 1.5f, 1.75f, 2f })
            {
                io.FontGlobalScale = uiScale = scale;
                width = (int)(1169 * scale); height = (int)(727 * scale);
                style.ItemSpacing = new Vector2(7, 5) * scale;
                Settle(); CheckChrome();
                if (scale == 2) Save("native-hall-2x");
            }
            maxRank = false; view.Race = default; io.FontGlobalScale = uiScale = 1; style.ItemSpacing = new(7, 5);
            width = 1186; height = 746; Settle();
            io.ConfigWindowsMoveFromTitleBarOnly = true;
            dragging = true;
            foreach (bool locked in new[] { true, false })
            {
                pinned = locked;
                io.AddMousePosEvent(380, 38); Settle(); io.AddMouseButtonEvent(0, true); Frame();
                io.AddMousePosEvent(430, 68); Settle(); io.AddMouseButtonEvent(0, false); Settle();
                Check(Vector2.Distance(windowAt, locked ? Vector2.Zero : new Vector2(50, 30)) < 2 && !nav.Stop && !nav.ToggleTour,
                       $"title dragging, pinned={locked} at {windowAt}");
            }
            dragging = false; io.ConfigWindowsMoveFromTitleBarOnly = false; io.AddMousePosEvent(-999, -999);
            Console.WriteLine("One title bar, drag lock, account strip, map and footer passed at 100-200% scale.");
            nav.Area = 4; Settle(); Save("native-mahjong-guide");
            nav.Area = 2; Settle(); Save("native-arcade");
            var timber = clicks["PlaceOutOnALimb"];
            var treeCenter = timber.At + timber.Size * .5f;
            io.AddMousePosEvent(treeCenter.X, treeCenter.Y); Settle(); Save("native-guide-axe");
            Check(sceneArt.Single(x => x.Art.StartsWith("stage-")).Art == "stage-axe", "arcade hovered poster");
            io.AddMousePosEvent(-999, -999);
            palette = 1; nav.Area = 1; Settle(); Save("native-card");
            palette = 2; nav.Area = 3; Settle(); Save("native-gate");
            palette = 0; nav.Area = 0; wide = true; Settle(); Save("native-wide");
            Check(clicks["Tour"].At.Y + clicks["Tour"].Size.Y < height, "wide footer clipped");
            nav.Area = 2; Settle(); Save("native-wide-arcade");
            nav.Area = 3; Settle(); Save("native-wide-gate");
            palette = 1; nav.Area = 1; Settle();
            palette = 2; nav.Area = 4; Settle(); Save("native-wide-mahjong");
            wide = false; palette = 0; nav.Area = 0;
            for (int selection = 18; selection <= 25; selection++)
            {
                view.Race = default(GuideRace).Read(0, selection, true, false, false, null, false);
                Settle();
                int course = (selection - 18) % 4;
                Check(sceneArt.Any(a => a.Art == "road" + course) && sceneArt.Any(a => a.Art == "breeze" + course), "home course " + selection);
                Check(sceneArt.Single(a => a.Art == "start-flag" + course).At.X < sceneArt.Single(a => a.Art == "finish-flag" + course).At.X, "missing start or finish marker " + selection);
                if (selection == 20) Save("native-home-forest");
            }
            view.Race = default;
            Check(GuideMetrics.Options.SequenceEqual(new[] { "跟随卫月", "100%", "125%", "150%", "175%", "200%" }),
                "one host preference and five unique fixed sizes");
            foreach (float host in new[] { 1f, 1.25f, 1.5f, 1.75f, 2f, 2.5f })
            {
                int migrated = GuideMetrics.Upgrade(0, host);
                Check(GuideMetrics.Scale(host, migrated) == MathF.Min(host, 1.75f), "preserve size on upgrade");
                Check(GuideMetrics.Scale(host, GuideMetrics.FollowHost) == host, "uncapped host scale");
                for (int value = 1; value <= GuideMetrics.Options.Length; value++)
                    Check(GuideMetrics.Upgrade(value, host) == value &&
                        (value == 1 || GuideMetrics.Scale(host, value) == 1f + (value - 2) * .25f), "preserve saved scale");
            }
            Check(GuideMetrics.Upgrade(-1, 2) == 1 && GuideMetrics.Upgrade(7, 1) == 1, "invalid preference fallback");
            width = 2048; height = 1309; Render.Density = uiScale = GuideMetrics.Scale(2, GuideMetrics.Upgrade(0, 2));
            maxRank = true;
            Settle(); CheckChrome(); Save("native-hall-175");
            nav.ShowLibrary(); Settle(); Save("native-menu-175");
            Check(Math.Abs(clicks["EntryHome"].At.Y - clicks["EntryAbout"].At.Y) < 1, "four columns at 2048");
            Check(clicks["EntryBattlehallCup"].At.Y + clicks["EntryBattlehallCup"].Size.Y < height - 30, "last entry clipped at 175%");
            Click("FoldMenu");
            current = NavItem.ChocoboBreeding;
            testRace.Mode = RaisingMode.Breed; testRace.Finished = true; testRace.Bird = mature;
            io.AddMousePosEvent(-999, -999); Settle(); Save("native-stable-175");
            Check(clicks.ContainsKey("ToRace") && !clicks.ContainsKey("Raise"), "finished racer must not queue");
            // Bounding rectangles from #evening at 1170x748 CSS pixels and 175% desktop DPI.
            void PreviewRect(string id, float x, float y, float w, float h)
            {
                var (pos, size) = clicks[id];
                Check(Vector2.Distance(pos, new Vector2(x, y) * 1.75f) < 5 && Vector2.Distance(size, new Vector2(w, h) * 1.75f) < 5,
                    $"evening mismatch {id} at {pos} size {size}");
            }
            PreviewRect("Mode", 462, 200, 663, 42);
            PreviewRect("Feather", 386, 284, 364, 41);
            PreviewRect("Hereditary", 386, 369, 364, 41);
            PreviewRect("Learned", 761, 369, 364, 41);
            PreviewRect("ToRace", 386, 528, 739, 46);
            Click("ToRace"); Check(testRace.Last == "race", "finished link must navigate only");
            width = 1170; height = 748; Render.Density = uiScale = 1; io.AddMousePosEvent(-999, -999); Settle(); Save("native-stable");
            Click("PerfectBird"); Click("AutoTrain");
            Check(testRace.Toggles.Contains("perfect") && testRace.Toggles.Contains("autoTrain"), "training switches");
            Click("AutoTrain"); Click("PerfectBird");
            Click("Mode"); Click("ModeOption0"); testRace.Finished = false; testRace.Bird = passport;
            io.AddMousePosEvent(-999, -999); Settle(); Save("native-train");
            Click("Raise"); Check(testRace.Last == "start", "level start");
            Click("TrainingPrefs"); Click("TrainStat2"); Check(testRace.Toggles.Contains("stat2"), "train stat");
            Click("TrainingPrefs"); testRace.OneFeed = true; Click("TrainNow"); Check(testRace.Last == "once", "train once");
            testRace.Blocked = true; Settle(); Click("Raise");
            Check(testRace.Last == "once" && !clicks.ContainsKey("TrainNow"), "blocked start");
            testRace.OneFeed = false; testRace.Blocked = false; testRace.Mode = RaisingMode.Breed; testRace.NeedPair = true; testRace.Colour = 2;
            testRace.Busy = true; Settle();
            Check(stripInk.Count(x => x.Art == "gil") == 1 && stripInk.Any(x => x.Art == "mgp") &&
                clicks.ContainsKey("StopStable") && !clicks.ContainsKey("StartGoal"),
                "active breeding retains the paid amounts and both currency icons");
            Click("StopStable"); Check(!testRace.Busy, "return from spending to estimate");
            io.AddMousePosEvent(-999, -999); Settle(); Save("native-mate");
            Check(clicks["SeeForms"].At.Y < height - 30, "forecast certificate link");
            Click("SeeForms"); Settle(); Check(clicks.ContainsKey("BackToStable"), "forecast forms popup");
            io.AddKeyEvent(ImGuiKey.Escape, true); Frame(); io.AddKeyEvent(ImGuiKey.Escape, false); Settle();
            Click("WaitAtGate"); Click("CoverLimits"); Click("BuyForms"); Settle();
            Check(clicks.ContainsKey("MorePermits") && !clicks.ContainsKey("Raise") && !clicks.ContainsKey("ToRace"), "pair controls");
            Click("CoverLimits"); testRace.NeedPair = false;
            io.AddMousePosEvent(267, 262); Settle(); io.AddMouseWheelEvent(0, -8); Settle();
            Check(pageScroll > 0 && clicks["SeeForms"].At.Y < height, "passport and forms reachable");
            Click("SeeForms"); Settle(); Check(clicks.ContainsKey("BackToStable"), "forms popup");
            Click("BackToStable"); targetScroll = 0;
            foreach (int n in new[] { 320, 480, 650, 805, 860, 980, 1170 })
            {
                width = n; height = 1400;
                foreach (var mode in Enum.GetValues<RaisingMode>())
                    foreach (var pair in new[] { false, true })
                    {
                        testRace.Mode = mode; testRace.NeedPair = pair; Settle();
                        Check(clicks["Mode"].Size.X > 70, "stable mode width " + n);
                        Check(clicks.ContainsKey(pair && mode != RaisingMode.OnlyRace ? "StartGoal" : "Raise"), "no stable CTA " + n);
                    }
            }
            current = NavItem.Home; maxRank = false; testRace.NeedPair = false;
            width = 925; height = 495; nav.ShowLibrary(); io.AddMousePosEvent(460, 300); Settle();
            var pinnedClose = clicks["FoldMenu"].At;
            float firstRow = clicks["EntryHome"].At.Y;
            io.AddMouseWheelEvent(0, -12); Settle(); Save("native-menu-scroll");
            Check(pageScroll == 0 && clicks["FoldMenu"].At == pinnedClose && clicks["EntryHome"].At.Y < firstRow - 100,
                "only the result list may scroll");
            Check(clicks["EntryBattlehallCup"].At.Y + clicks["EntryBattlehallCup"].Size.Y < height - 15, "library scroll reaches last row");
            Click("EntryBattlehallCup"); Check(nav.Requested == NavItem.BattlehallCup, "last row input");
            Click("FoldMenu"); Click("Menu"); Settle();
            Check(clicks["EntryHome"].At.Y == firstRow, "reopen starts at top");
            io.AddInputCharacter('培'); io.AddInputCharacter('养'); Settle();
            Check(nav.Query == "培养" && clicks.ContainsKey("EntryChocoboBreeding") && !clicks.ContainsKey("EntryHome"),
                "search accepts Chinese input after scrolling and reopening");
            Click("FoldMenu");
            width = 280; height = 240; active = true; nav.ShowLibrary(); Settle();
            var smallClose = clicks["FoldMenu"].At;
            float menuY = clicks["EntryHome"].At.Y;
            Check(menuY >= smallClose.Y + 34 && menuY + clicks["EntryHome"].Size.Y <= height - 12, "minimum directory first row");
            io.AddMousePosEvent(140, menuY + 15); Settle();
            for (int swipe = 0; swipe < 6; swipe++) { io.AddMouseWheelEvent(0, -12); Settle(); }
            Save("native-menu-mini");
            var lastMenuRow = clicks["EntryBattlehallCup"].At.Y;
            Check(clicks["FoldMenu"].At == smallClose && lastMenuRow >= menuY - 1 && lastMenuRow < height - 56,
                $"minimum active window scrolls to end, first {menuY} last {lastMenuRow}");
            Click("EntryBattlehallCup"); Check(nav.Requested == NavItem.BattlehallCup, "compact directory last row input");
            Click("FoldMenu"); Check(!nav.Library, "minimum window dismiss");
            active = false; io.AddMousePosEvent(-999, -999);
            Console.WriteLine("Evening scale, stable panels and fixed library header passed at 2048x1309 and compact widths.");
            width = 1186; height = 746; Render.Density = uiScale = 1; maxRank = false;
            nav.ShowLibrary(); Settle(); Save("native-menu");
            Check(clicks["EntryBattlehallCup"].At.Y + clicks["EntryBattlehallCup"].Size.Y < height - 5, "directory cropped");
            Click("FoldMenu"); Check(!nav.Library && nav.Requested == null && !nav.ToggleTour && !nav.Stop, "close library");
            foreach (var dest in new[] { NavItem.Home, NavItem.Stats, NavItem.Settings })
            {
                Click(dest.ToString()); Check(nav.Requested == dest && !nav.ToggleTour && !nav.Stop, "header route " + dest);
            }
            nav.Close(); width = 510; height = 1050; Settle(); Save("native-tall");
            foreach (var test in new[] { (389u, 1, "太阳海岸"), (390u, 0, "荒野大道"), (391u, 2, "恬静小路") })
            {
                GuideRace live = default;
                live = live.Read(0, 21, true, false, false, null, false);
                Check(!live.Running && live.Percent == 0 && live.Random, "queue reset");
                live = live.Read(test.Item1, 21, true, true, false, 42.25f, false);
                Check(live.Track == test.Item2 && live.Title == test.Item3 && !live.Random, "wrong track");
                Check(live.Running && live.Percent == 42.25f, "bad race reading");
                var fractional = live.Read(test.Item1, 21, true, true, false, 42.8f, false);
                Check(fractional.Percent == 42.8f && fractional.DistanceLabel == "43%", "inconsistent HUD percentage");
                var waiting = live.Read(test.Item1, 21, true, false, false, 0, false);
                Check(!waiting.Running && waiting.Percent == 0, "running before start");
                var lost = live.Read(test.Item1, 21, true, true, false, null, false);
                Check(lost.Percent == 42.25f && !lost.Running, "missing progress changed position");
                Check(lost.Read(test.Item1, 21, true, true, false, float.NaN, false).Percent == 42.25f, "invalid progress");
                var finish = lost.Read(test.Item1, 21, true, true, false, 99.1f, true);
                Check(finish.Percent == 100 && finish.Ended && !finish.Running, "finish");
                Check(finish.Read(test.Item1, 21, true, false, true, 0, false).Percent == 100, "finish lost while settling");
                Check(finish.Read(0, 21, true, false, false, null, false).DistanceLabel == "起点", "new queue label");
                Check(finish.Read(0, 21, true, false, true, null, false).Percent == 100, "finish went backwards");
                Check(finish.Read(0, 21, true, false, false, null, false).Percent == 0, "finish leaked to queue");
                Check(finish.Read(test.Item1, 21, false, false, false, null, false).Percent == 0, "stale when inactive");
                Check(live.Read(test.Item1, 21, true, true, false, -5, false).Percent == 0, "negative value");
                Check(live.Read(test.Item1, 21, true, true, false, 101, false).Percent == 100, "over 100");
            }
            for (int i = 0; i < 24; i++)
            {
                var (a, b) = StarryView.UV(i); Check(a.X >= 0 && b.X <= 1 && a.Y >= 0 && b.Y <= 1 && a.X < b.X && a.Y < b.Y, "bad UV");
            }
            foreach (var w in new[] { 175, 248, 315, 460, 700, 840, 1160, 1480, 2460 })
            {
                var (pole, flagWidth) = GuideRace.Flag(w, 130);
                Check(pole > 0 && pole - flagWidth * GuideRace.MastOffset + flagWidth <= w, "flag cut off");
                float far = -1, bird = MathF.Round(Math.Min(130, w * .32f));
                for (int k = 0; k <= 100; k++)
                {
                    float x = GuideRace.Left(w, bird, k, pole, flagWidth);
                    Check(x + bird * .14f >= flagWidth * 34 / GuideRace.FlagPixels, "tail covers the tip");
                    Check(x >= far && x + bird * 74 / 78 <= w && x >= 0, "bird clipped or reversed");
                    far = x;
                }
            }
            height = 880; palette = 0; nav.Close(); wide = false;
            foreach (var w in new[] { 320, 390, 620, 805, 918, 1186, 1460 })
                foreach (var item in StarIndex.Skip(1))
                {
                    current = item.Key; width = w; Settle();
                }
            Click("CloseWindow"); Check(nav.CloseWindow && !nav.Stop && !nav.Minimized, "header X stopped a task");
            // Use real ImGui pointer events on the native grip, without a synthetic resize callback.
            current = NavItem.Home; width = 1186; height = 746; active = true; nav.Close(); wide = false;
            io.AddMousePosEvent(-999, -999); Settle();
            resizing = true;
            void DragGrip(float dx, float dy)
            {
                Vector2 before = measured, grip = windowAt + before - new Vector2(4);
                io.AddMousePosEvent(grip.X, grip.Y); Settle();
                io.AddMouseButtonEvent(0, true); Frame();
                const int steps = 12;
                for (int step = 1; step <= steps; step++)
                {
                    io.AddMousePosEvent(grip.X + step * dx / steps, grip.Y + step * dy / steps);
                    Frame();
                    if (nav.Library) CheckCentred();
                }
                Settle();
                io.AddMouseButtonEvent(0, false); Settle();
                Check(Math.Abs(measured.X - before.X - dx) <= 2 && Math.Abs(measured.Y - before.Y - dy) <= 2,
                      $"grip resize {before} -> {measured} requested {dx}, {dy}");
                Check(!nav.Stop && !nav.ToggleTour && !nav.CloseWindow && !nav.Minimized, "resizing activated a button");
            }
            void CheckCentred()
            {
                var (pos, size) = view.DirectoryRect;
                Vector2 margin = pos - windowAt;
                Vector2 skew = 2 * margin + size - measured;
                Check(clicks.ContainsKey("FoldMenu") && Math.Abs(skew.X) <= 1 && Math.Abs(skew.Y) <= 1 &&
                      margin.X >= 7 * uiScale && margin.Y >= 7 * uiScale,
                      $"directory off-centre at {measured}/{uiScale} pos={pos} size={size} delta={skew}");
            }
            DragGrip(-334, -154); DragGrip(222, 76);
            var smallDisplay = io.DisplaySize;
            io.DisplaySize = new(3712, 2180);
            windowOrigin = new(107, 51);
            nav.ShowLibrary();
            foreach (float scale in new[] { 1, 1.25f, 1.5f, 1.75f, 2 })
            {
                io.FontGlobalScale = uiScale = scale;
                foreach (bool running in new[] { false, true })
                {
                    active = running;
                    resizing = false;
                    width = (int)(scale * 1191); height = (int)(scale * 785);
                    Settle(); CheckCentred();
                    resizing = true;
                    DragGrip(-MathF.Round(700 * scale), -MathF.Round(450 * scale));
                    DragGrip(MathF.Round(861 * scale), MathF.Round(558 * scale));
                    Check(nav.Library, "drag closed the menu");
                }
            }
            Console.WriteLine("Directory centred to one device pixel during 240 drag steps across five scales, idle and running.");
            nav.Close(); io.FontGlobalScale = uiScale = 1;
            windowOrigin = Vector2.Zero;
            width = 1186; height = 746;
            io.DisplaySize = smallDisplay;
            Console.WriteLine($"Window grip: native drag smaller, larger, no task actions, final size {measured}");
            resizing = false; active = false; io.AddMousePosEvent(-999, -999); Settle();
            var initialViewport = io.DisplaySize;
            width = 1120; height = 772; io.DisplaySize = new(width, height);
            current = NavItem.ChocoboBreeding; view.Race = default; nav.Close();
            book.Open(nameRows, 0);
            Check(book.Pages == 17 && book.Matches.Count == 679, "Chinese name count");
            var spans = "A-B|B-D|D-F|F-G|G-H|H-J|J-L|L-M|M-N|O-R|R-S|S-T|T-W|W-X|X-Y|Y|Y-Z".Split('|');
            var seenWords = new List<uint>();
            for (int i = 0; i < book.Pages; i++)
            {
                book.Jump(i);
                for (int k = book.Start; k < book.End; k++) seenWords.Add(book.Matches[k].Id);
                if (File.Exists(sourceText)) Check(book.PageLabel(i) == $"{i + 1} / 17    {spans[i]}", "page label " + book.PageLabel(i));
            }
            Check(chineseRows.Select(t => t.Id).SequenceEqual(seenWords), "lost name or duplicate ID");
            if (File.Exists(sourceText))
            {
                book.Search("阿尔法"); Check(book.PageLabel(0) == "1 / 1    A", "pinyin filter");
                book.Search("Éternelle"); Check(book.Pages == 0, "foreign entries");
                book.Search("s"); Check(book.Pages >= 2 && book.Matches.All(w => w.Text.All(c => c > '\u3400')), "initial lookup");
                book.Search("a"); Check(book.Matches.Any(w => w.Text == "阿尔法") && book.PageLabel(0) == "1 / 1    A", "initial A");
                book.Open(nameRows, 3); Check(book.Page == 0 && !book.Matches.Any(w => w.Id == 3), "old foreign choice");
            }
            book.Search("  "); Check(book.Page == 0 && book.Pages == 17, "search reset");
            book.Search(chineseRows[^1].Text); Check(book.Matches.Any(r => r.Id == chineseRows[^1].Id), "name filtering lost id");
            book.Search("~missing~"); Check(book.Pages == 0 && book.Page == 0 && book.End == 0, "no matches");
            testRace.Mode = RaisingMode.Pedigree; targetScroll = 0;
            Click("PedigreeOptions"); Click("NameFirst"); Settle();
            Check(clicks.ContainsKey("NextWord") && clicks.ContainsKey("Word" + chineseRows[0].Id), "open first name");
            Save("native-names"); Click("NextWord"); Click("NextWord"); Settle();
            Check(clicks.ContainsKey("Word" + chineseRows[80].Id), "past first 80");
            Click("Word" + chineseRows[80].Id); Settle();
            Check(testRace.First == chineseRows[80].Id && !clicks.ContainsKey("NextWord"), "first name row ID");
            Click("NameFirst"); Settle(); Check(clicks.ContainsKey("Word" + chineseRows[80].Id), "reopen selected page");
            Click("PrevWord"); Click("RandomWord"); Check(testRace.First == 0, "random name");
            testRace.First = chineseRows[0].Id; testRace.LastName = chineseRows[^1].Id;
            Click("NameLast"); Settle(); Check(clicks.ContainsKey("Word" + chineseRows[^1].Id), "last word");
            Click("NextWord"); Settle(); Check(clicks.ContainsKey("Word" + chineseRows[^1].Id), "past end"); Save("native-name-end");
            Click("Word" + chineseRows[^2].Id); Settle(); Check(testRace.LastName == chineseRows[^2].Id, "second name row ID");
            io.DisplaySize = initialViewport;
            Console.WriteLine("Name picker: 679 Chinese non-contiguous IDs, 17 pages, pinyin ranges, forward/back, selection, search, empty and both slots passed.");
            current = NavItem.ChocoboRacing;
            width = 1186; height = 746; raceDesk = true;
            view.Race = default(GuideRace).Read(0, 18, false, false, false, null, false);
            io.AddMousePosEvent(-90, -90); Settle(); Save("native-race-desk");
            Check(clicks["StartRaces"].At.Y < clicks["BirdDetails"].At.Y && starts == 0, "race layout or implicit start");
            height = 910; Settle(); Save("native-race-full");
            Click("RaceSettings"); Settle(); Check(clicks.ContainsKey("Prefs.Path") && starts == 0, "advanced race settings");
            Click("AcceptPrefs"); Settle(); Check(!clicks.ContainsKey("Prefs.Path") && starts == 0, "close race settings");
            Click("Track"); Settle(); Check(!clicks.ContainsKey("RaceGoalType") && starts == 0, "course menu");
            void Dismiss()
            {
                io.AddMousePosEvent(30, 150); Frame();
                io.AddMouseButtonEvent(0, true); Frame(); io.AddMouseButtonEvent(0, false); Settle();
            }
            io.AddKeyEvent(ImGuiKey.Escape, true); Frame(); io.AddKeyEvent(ImGuiKey.Escape, false); Settle();
            Check(!clicks.ContainsKey("TrackOption0"), "escape left course menu open");
            Click("RaceGoal"); Settle();
            Check(clicks.ContainsKey("RaceGoalType") && starts == 0, $"race goal popup: {starts} {string.Join(",", clicks.Keys)}");
            Dismiss(); Click("BirdDetails"); Settle(); Dismiss();
            Click("StartRaces"); Check(starts == 1, "race start button");
            blocked = true; Settle(); Check(!clicks.ContainsKey("StartRaces"), "still able to start without a bird");
            Click("OpenRaising"); Check(nav.Requested == NavItem.ChocoboBreeding && starts == 1, "raising shortcut");
            blocked = false;
            foreach (int small in new[] { 320, 540, 710, 866, 930, 1186 })
            {
                width = small; height = 1750; Settle();
                Check(clicks["Track"].At.Y < clicks["RaceGoal"].At.Y &&
                    clicks["StartRaces"].At.Y < clicks["BirdDetails"].At.Y && starts == 1, "race responsive " + width);
            }
            raceDesk = false;
            width = 1186; height = 420;
            for (int roulette = 18; roulette <= 25; roulette++)
            {
                lastPoster = "";
                view.Race = view.Race.Read(0, roulette, false, false, false, null, false); Settle();
                var key = new[] { "bird", "bird-coast", "bird-forest", "bird-random" }[(roulette - 18) % 4];
                Check(lastPoster == "stage-" + key, "wrong race poster " + roulette + " " + lastPoster);
                Check(!sceneArt.Any(a => a.Art.Contains("-flag")), "course marker overlay on tracking shot " + roulette);
                if (roulette < 22) Save("native-track-" + key);
            }
            view.Race = view.Race.Read(390, 21, true, true, false, 65.4f, false);
            Settle(); Save("native-race");
            Check(sceneArt.Any(a => a.Art == "road0"), "wrong live desert");
            for (int i = 0; i < 12; i++) { Frame(); Check(view.Race.Percent == 65.4f, "wall time changed the position"); }
            view.Race = view.Race.Read(391, 21, true, true, false, 37.5f, false); Settle(); Save("native-race-forest");
            Check(sceneArt.Any(a => a.Art == "road2") && sceneArt.Any(a => a.Art == "breeze2"), "wrong live forest");
            view.Calm = true;
            view.Race = view.Race.Read(389, 21, true, true, false, 92.5f, false); Settle();
            Check(sceneArt.Any(a => a.Art == "road1"), "wrong live coast");
            Check(view.Race.Percent == 92.5f, "reduced motion stopped reading progress");
            width = 405; view.Race = view.Race.Read(391, 21, true, true, false, 100, true);
            Settle(); Save("native-finish");
            foreach (int w in new[] { 65, 92, 133, 209, 320, 466, 645, 950, 1500, 2350 })
                foreach (int h in new[] { 12, 16, 18, 24, 32, 48 })
                {
                    int previous = -1;
                    foreach (float fraction in new[] { -2f, 0f, .2f, 1f, 6f, 15f, 20f, 30f, 33.5f, 70f, 99.8f, 100f, 120f })
                    {
                        var (cap, room, lit, cells) = StarryView.GaugeSize(w, h, fraction);
                        Check(cap * 2 + room == w && lit >= previous && lit >= 0 && lit <= room, "invalid gauge bounds");
                        Check(cells >= 5 && cells <= 80 && cells % 5 == 0, "meter sheet bounds");
                        Check(Math.Abs(lit - Math.Clamp(fraction, 0, 100) * room / 100f) <= 1, "wrong length");
                        Check((lit == 0) == (fraction <= 0) && (lit == room) == (fraction >= 100), "false empty or full");
                        previous = lit;
                    }
                }
            Check(StarryView.MeterTint(1, 15) == 6 && StarryView.MeterTint(1, 15.1f) == 3, "red stamina");
            Check(StarryView.MeterTint(1, 30) == 3 && StarryView.MeterTint(1, 30.01f) == 2, "amber stamina");
            Check(StarryView.MeterTint(7, 6) == 2, "low stat mistaken for remaining stamina");
            Check(StarryView.GaugeSize(360, 20, float.NaN).Fill == 0, "NaN meter");
            meterDemo = true; recordInk = true;
            width = 956; height = 612; view.Calm = true;
            view.Race = view.Race.Read(390, 18, true, true, false, 66, false);
            Settle(); Save("native-gauges");
            var snapshot = ink.ToArray(); Check(snapshot.Length > 50, "missing gauges");
            for (int n = 0; n < 16; n++) { Frame(); Check(snapshot.SequenceEqual(ink), "motion in quiet mode"); }
            view.Calm = false;
            bool animated = false;
            for (int n = 0; n < 95; n++) { Frame(); animated |= !snapshot.SequenceEqual(ink); }
            Check(animated, "no shimmer or pulse");
            view.Calm = true; stamina = 6; view.Race = view.Race.Read(389, 19, true, true, false, 100, true);
            foreach (int w in new[] { 320, 355, 391, 421, 502, 549, 645, 770, 890, 1188 })
            {
                width = w; height = w < 550 ? 748 : 684; Settle();
                Check(ink.All(x => x.Item1.X >= 0 && x.Item2.X <= w && x.Item2.Y <= height && x.Item4.X >= 0 && x.Item4.Y >= 0 && x.Item5.X <= 1 && x.Item5.Y <= 1), "gauge clipping or invalid UV at " + w);
                if (w == 391) Save("native-gauges-slim");
            }
            recordInk = false; meterDemo = false;
            Console.WriteLine("Gauge coverage: 10 widths, 6 heights, 0-100%, color thresholds, quiet and active readouts passed.");
            current = NavItem.Home; view.Calm = false; view.Race = default;
            Console.WriteLine("Live position, finish, missing data, 3 territories, 28 scenes and right-hand control placement passed.");
            examples = new Samples(view) { ActiveClimb = true };
            current = NavItem.Cliffhanger; view.Calm = false; width = 1104; height = 610;
            view.RescuePose = 7; view.RescueEast = false; Settle(); Save("native-rescue");
            view.RescuePose = 15; view.RescueEast = true; Settle(); Save("native-colossus"); view.RescueEast = false; view.RescuePose = -1;
            Check(Render.Drawn == 90, "missing a sheet, icon, map, promenade or course: " + Render.Drawn);
            current = NavItem.LeapOfFaith; view.Calm = false; width = 1104; height = 610;
            Settle(); Save("native-leap"); examples = null;
            current = NavItem.Settings; nav.ShowLibrary(); nav.Query = "投篮"; width = 1060; height = 690; active = true;
            Click("Minimize");
            Check(nav.Minimized && nav.Library && nav.Query == "投篮" && !nav.Stop && !nav.ToggleTour, "fold keeps navigation and active session");
            width = 976; height = 186;
            Settle();
            Check(clicks.Count == 4 && clicks.ContainsKey("CloseWindow") && clicks.ContainsKey("RibbonSize") && clicks.ContainsKey("Restore") && clicks.ContainsKey("RibbonDrag"), "hidden guide still accepts input");
            for (int i = 0; i < 16; i++) Frame();
            Save("native-mini-idle");
            CheckRibbonMeters(Check);
            foreach (var sample in new[]{ (NavItem.SliceIsRight, 210, 270), (NavItem.AnyWayTheWindBlows, 36, 75), (NavItem.AirForceOne, 64, 180) })
            {
                var m = RibbonMeter.Countdown(sample.Item2, sample.Item3, "剩余", "")!.Value;
                strip = new(sample.Item1, "进行中", m.Label, m.Value);
                Settle();
                Save("live-meter-" + strip.Art);
            }
            strip = new(NavItem.CuffACur, "前往街机", "");
            Settle(); Save("live-meter-working");
            io.AddMousePosEvent(-999, -999);
            view.TraceText = (text, p, size) => typeRuns.Add((text, (int)p.X, (int)p.Y, (int)size));
            foreach (float scale in new[] { 1f, 1.25f, 1.5f, 1.75f, 2f })
            {
                io.FontGlobalScale = uiScale = scale;
                foreach (int span in new[] { 280, 329, 400, 487, 649, 814, 975, 976 })
                {
                    var dims = Vector2.Round(StarryView.RibbonSize(span, 1920) * scale);
                    width = (int)dims.X; height = (int)dims.Y;
                    Settle();
                    foreach (int value in new[] { 0, 622193, 9999999 })
                    {
                        stripMgp = value;
                        strip = value switch
                        {
                            0 => new(NavItem.Home, "空闲", ""),
                            622193 => new(NavItem.GateRunner, "机遇任务间隙", ""),
                            _ => new(NavItem.ChocoboRacing, "恬静小路", "100%", 1, Place: 8, Stamina: 100)
                        };
                        Frame();
                        CheckWindowKeys(true);
                        var balances = typeRuns.Where(t => t.Text.Contains("金碟币")).ToList();
                        Check(balances.Count == 1 && balances[0].Text == $"{value:N0} 金碟币" &&
                              balances[0].X > 0 && balances[0].X < clicks["Restore"].At.X, "ribbon balance lost or duplicated");
                        if (value == 9999999 && span == 976)
                            Check(typeRuns.Any(t => t.Text == "第 8 名") && typeRuns.Any(t => t.Text == "100%"),
                                  "race readout displaced by balance");
                    }
                }
            }
            Console.WriteLine("Window controls and live balance passed at 100–200% with 8 compact widths and 3 balances.");
            view.TraceText = null;
            stripMgp = 366786;
            foreach (float scale in new[] { 1.75f, 2f })
            {
                io.FontGlobalScale = uiScale = scale;
                var dims = Vector2.Round(StarryView.RibbonSize(976, 1920) * scale);
                width = (int)dims.X; height = (int)dims.Y;
                foreach (var item in new[] { NavItem.Mahjong, NavItem.GateRunner, NavItem.JumboCactpot, NavItem.OutOnALimb, NavItem.KeyboundBrawler })
                {
                    strip = item switch
                    {
                        NavItem.Mahjong => new(item, "初级多玛方城桌", "2 / 3 局", 2f / 3),
                        NavItem.JumboCactpot => new(item, "每周选号", "1 / 1 张", 1),
                        NavItem.OutOnALimb => new(item, "砍伐树木", "1 / 3 局", 1f / 3),
                        NavItem.KeyboundBrawler => new(item, "连按", "1 / 3 局", 1f / 3),
                        _ => new(item, "机遇任务间隙", "")
                    };
                    Settle();
                    for (int j = 0; j < 145; j++) Frame();
                    int warmRibbon = Render.Uploads;
                    for (int j = 0; j < 140; j++) Frame();
                    Check(Render.Uploads == warmRibbon, $"Ribbon repeated uploads: {item} ×{scale} = {Render.Uploads - warmRibbon}");
                    if (scale == 1.75f) Save($"native-high-{strip.Art}");
                }
            }
            Console.WriteLine("Ribbon textures passed 140 warm frames per activity at 175% and 200%.");
            strip = new(NavItem.Home, "空闲", "");
            io.FontGlobalScale = uiScale = 1;
            width = 976; height = 186; Settle();
            var grip = clicks["RibbonSize"];
            var grab = grip.At + grip.Size * .7f;
            io.AddMousePosEvent(grab.X, grab.Y); Frame();
            io.AddMouseButtonEvent(0, true); Frame();
            io.AddMousePosEvent(grab.X - 62, grab.Y); Frame();
            Check(adjusted == -62 && nav.Minimized && !nav.Stop, "resize gesture");
            io.AddMouseButtonEvent(0, false); Frame();
            Check(adjusted == 0, "stuck resizing");
            io.AddMousePosEvent(-100, -100); Frame();
            Check(StarryView.RibbonSize(1280, 1920).X == 976 && StarryView.RibbonSize(1, 1920).X == 280, "resize limits");
            Check(StarryView.RibbonSize(976, 730).X == 724, "screen resize");
            // 240 is the clamped width on a display with 246 available pixels.
            foreach (int w in new[] { 240, 280, 320, 390, 440, 544, 620, 720, 852, 976 })
            {
                var extent = StarryView.RibbonSize(w, w == 240 ? 246 : 1920);
                Check(extent.X == w, "unexpected clamped width " + w);
                width = w; height = (int)extent.Y;
                Check(height is >= 116 and <= 186, "mini height " + w);
                for (int selection = 18; selection <= 25; selection++)
                {
                    view.Race = default(GuideRace).Read(0, selection, true, false, false, null, false);
                    strip = RibbonStatus.RaceStrip(view.Race, null, null, "排队中"); Frame();
                    int course = (selection - 18) % 4;
                    Check(stripInk.Any(a => a.Art == "road" + course) && stripInk.Any(a => a.Art == "breeze" + course), "queue art " + selection);
                    Check(stripInk.Single(a => a.Art == "start-flag" + course).A.X < stripInk.Single(a => a.Art == "finish-flag" + course).A.X, "flag terrain in queue " + selection);
                    Check(!stripInk.Any(a => a.Art.StartsWith("mini-land")), "unrelated landscape during queue");
                }
                foreach (uint territory in new uint[] { 390, 389, 391 })
                {
                    var r = default(GuideRace).Read(territory, 21, true, true, false, 0, false);
                    float last = float.MinValue;
                    foreach (var pct in new[] { 0f, 1, 17, 40, 72, 97, 100 })
                    {
                        view.Race = r = r.Read(territory, 21, true, true, false, pct, pct == 100);
                        strip = RibbonStatus.RaceStrip(r, 3, 100 - pct, "排队中");
                        Frame();
                        Check(strip.Fraction == pct / 100 && strip.Won == (pct == 100), "live fraction mismatch");
                        Check(stripInk.Any(a => a.Art == "road" + r.Track) && stripInk.Any(a => a.Art == "breeze" + r.Track), "missing local course");
                        var runner = stripInk.Single(a => a.Art == "runner");
                        Check(runner.A.X >= last && runner.A.Y > 0 && runner.B.Y <= height, "mini runner backward or clipped");
                        last = runner.A.X;
                        Check(stripInk.Any(a => a.Art == "mini-pop") == strip.Won, "early or absent celebration");
                        Check(stripInk.Any(a => a.Art == "mini-dust") == (pct > 58 && pct < 100), "finish dust active outside sprint");
                        if (w == 976 && territory == 390 && pct == 40) Save("native-mini-race");
                        if (w == 976 && territory == 391 && pct == 40) Save("native-mini-forest");
                        if (w == 390 && territory == 389 && pct == 100) Save("native-mini-slim");
                    }
                }
                foreach (var entry in StarIndex.Where(x => x.Key != NavItem.Timeline
                    && x.Key != NavItem.ChocoboRacing && x.Group is not ("系统" or "开发")))
                {
                    strip = new(entry.Key, "等待 · 真实任务详情需要在小窗口截断", "8 / 11 跳", .66f, "领鸟 28:07");
                    Frame();
                    Check(stripInk.Any(a => a.Art == "mini-land" + strip.Land(w < 350)), "missing theatre " + entry.Key);
                    var trees = stripInk.Where(a => a.Art is "mini-bower" or "mini-bower-short").ToArray();
                    var cabins = stripInk.Where(a => a.Art is "mini-lodge" or "mini-hut").ToArray();
                    Check(trees.Length == (strip.Art == "axe" ? 1 : 0) && cabins.Length == trees.Length,
                        "woodland on wrong stage " + entry.Key);
                    var furniture = stripInk.Where(a => a.Art is "mini-phonograph" or "mini-pipes").ToArray();
                    Check((strip.Art == "keys" || furniture.Length == 0) && furniture.Length is 0 or 2 &&
                        furniture.All(a => a.A.X >= 0 && a.B.X <= width && a.A.Y >= 0 && a.B.Y <= height),
                        "clipped or misplaced stage furniture " + w);
                    if (strip.Art == "keys" && w is 280 or 976)
                        Check(furniture.Length == (w == 976 ? 2 : 0), "wrong terrace layout " + w);
                    Check(stripInk.Count(a => a.Art == "mini-jamb") == (strip.Art == "claw" ? 2 : 0), "glass cabinet edges " + entry.Key);
                    var lighting = strip.Land(w < 350) switch
                    {
                        3 or 19 or 25 => "mini-night",
                        7 or 8 => "mini-sky",
                        var n => $"mini-light{n}"
                    };
                    Check(stripInk.Count(a => a.Art == lighting) == 1, "lighting plane " + strip.Art + " at " + w);
                    var targets = stripInk.Where(a => a.Art == "mini-target").ToArray();
                    Check((strip.Art == "air" || targets.Length == 0) && targets.Length % 2 == 0
                        && targets.All(a => a.A.X >= 0 && a.B.X <= width && a.A.Y >= 0 && a.B.Y <= height),
                        "clipped or misplaced side target " + w);
                    if (strip.Art == "air" && w == 976) Check(targets.Length == 4, "missing side targets");
                    if (strip.Art == "axe")
                    {
                        var tree = trees.Single();
                        var cabin = cabins.Single();
                        Check(tree.Art == (w is 320 or 390 or 440 ? "mini-bower-short" : "mini-bower") &&
                            tree.B.X > 0 && tree.B.X < width / 2, "wrong left canopy " + w);
                        Check(cabin.Art == (w <= 320 ? "mini-hut" : "mini-lodge") &&
                            cabin.A.X > width / 2 && cabin.B.X <= width && cabin.A.Y >= 0 && cabin.B.Y <= height,
                            "clipped cabin " + w);
                    }
                    if (strip.Art is "leap" or "rescue" or "colossus")
                        Check(stripInk.Any(a => a.Art == "mini-walker"), "walker " + entry.Key);
                    else if (strip.Land(w < 350) == 8)
                        Check(stripInk.Any(a => a.Art == "mini-egg"), "paddock");
                    else
                    {
                        string prefix = w < 350 ? "mini-fit-" : "mini-";
                        bool fullLoop = w is 280 or 976;
                        // Exercise the long, clipped readout above, then capture the actual
                        // activity copy instead of a jump counter on every proof image.
                        strip = strip.Art switch
                        {
                            "mahjong" => new(entry.Key, "初级多玛方城桌", "2 / 3 局", 2f / 3),
                            "keys" => new(entry.Key, "打字迎击", "1 / 3 局", 1f / 3),
                            "lotto" => new(entry.Key, "每周选号", "1 / 1 张", 1),
                            "scratch" => new(entry.Key, "每日刮奖", "1 / 3 张", 1f / 3),
                            "axe" => new(entry.Key, "砍伐树木", "1 / 3 局", 1f / 3),
                            _ => strip
                        };
                        if (fullLoop) Frame();
                        var seen = new HashSet<int>();
                        for (int j = 0; j < (fullLoop ? 136 : 1); j++)
                        {
                            if (j > 0) Frame();
                            int pose = (int)((long)(ImGui.GetTime() * 1000) / 46 % 48);
                            string key = prefix + (pose % 2 == 1 ? "half-" : "") + strip.Art;
                            Check(stripInk.Any(a => a.Art == key), $"missing {key} at {w}, pose {pose}");
                            var uv = stripInk.Single(a => a.Art == key).U;
                            int frame = (int)MathF.Round(uv.X * 6) + 6 * (int)MathF.Round(uv.Y * 4);
                            Check(frame == pose / 2, $"wrong frame {frame} for {key}, pose {pose}");
                            if (seen.Add(pose) && pose == (strip.Art == "axe" ? 34 : 14) && fullLoop &&
                                strip.Art is "mahjong" or "keys" or "lotto" or "scratch" or "axe")
                                Save($"native-mini-{strip.Art}-{w}");
                        }
                        if (fullLoop)
                        {
                            Check(seen.Count == 48, $"incomplete {strip.Art} cycle, {w}");
                            strip = strip with { Held = true };
                            Frame();
                            Check(stripInk.Any(a => a.Art == prefix + strip.Art && a.U == Vector2.Zero), "held " + strip.Art);
                        }
                    }
                    Check(!nav.Stop && !nav.ToggleTour && nav.Requested == null && nav.Library && nav.Minimized, "task mutated by strip");
                }
            }
            strip = new(NavItem.ChocoboBreeding, "使用 3 级饲料", "已训练 3 次", Training: true); Frame();
            strip = new(NavItem.Cliffhanger, "巨人柱", "7 / 11 跳", 7f / 11, East: true); Frame(); Save("native-mini-rescue");
            strip = new(NavItem.LeapOfFaith, "等待落地", "0 / 12 跳", 0); Frame();
            Vector2 Walker() => stripInk.Single(a => a.Art == "mini-walker").A;
            var firstWalker = Walker();
            strip = strip with { Progress = .12f }; Frame();
            var points = new List<Vector2>();
            for (int i = 0; i < 30; i++) { Frame(); points.Add(Walker()); }
            Check(points.Select(x => x.X).Distinct().Count() >= 8 && points.Min(x => x.Y) < points.Last().Y && points.Last().X > firstWalker.X, "confirmed jump arc");
            Check(points.TakeLast(8).Distinct().Count() == 1, "traveller kept moving without a new landing");
            strip = strip with { Progress = .25f, Held = true }; Frame();
            var placed = Walker();
            for (int j = 0; j < 24; j++) { Frame(); Check(Walker() == placed, "movement during handoff"); }
            view.Race = default(GuideRace).Read(389, 21, true, true, false, 63.25f, false);
            strip = RibbonStatus.RaceStrip(view.Race, 4, 42, "");
            Frame();
            var oldX = stripInk.Single(x => x.Art == "runner").A.X;
            view.Race = view.Race.Read(389, 21, true, true, false, null, false);
            strip = RibbonStatus.RaceStrip(view.Race, null, null, "");
            for (int j = 0; j < 25; j++)
            {
                Frame();
                Check(stripInk.Single(a => a.Art == "runner").A.X == oldX && !view.Race.Running && strip.Place == null && strip.Stamina == null, "lost sample moved or invented telemetry");
            }
            view.Calm = true; Frame();
            var still = stripInk.ToArray();
            for (int j = 0; j < 26; j++) { Frame(); Check(still.SequenceEqual(stripInk), "quiet mini motion"); }
            view.Calm = false; view.Race = view.Race.Read(144, 19, true, false, false, null, false);
            strip = RibbonStatus.RaceStrip(view.Race, null, null, "排队中");
            Frame();
            Check(strip.Fraction == 0 && stripInk.Single(a => a.Art == "runner").A.X < oldX && !view.Race.InRace, "queue did not return to start");
            Check(Render.SharpSources == 236, "a pixelated sprite went through the fallback: " + Render.SharpSources);
            Check(Render.Drawn == 239, "missing miniature imagery " + Render.Drawn);
            Click("CloseWindow"); Check(nav.CloseWindow && !nav.Minimized && nav.Library && !nav.Stop, "ribbon X");
            nav.Minimized = true;
            Click("Restore");
            Check(!nav.Minimized && nav.Library && nav.Query == "投篮" && !nav.Stop && !nav.ToggleTour, "restore lost navigation");
            width = 960; height = 700; Frame();
            Check(clicks.ContainsKey("Minimize") && !clicks.ContainsKey("Restore"), "full header failed to return");
            nav.Close(); active = false;
            Click("Minimize"); Settle(); Click("RibbonDrag"); Click("RibbonDrag");
            Check(!nav.Minimized && !nav.Stop && current == NavItem.Settings, "double click did not return to settings");
            Console.WriteLine("Ribbon checks passed: 149 layers, 48 poses × 20 activities in both layouts, 3 shared courses plus random queue, 10 widths, queue, loss of HUD, finish, quiet and restore.");
            CheckGuide();
            // Let both the animated poster and firework overlay loop twice.
            // No new texture may be uploaded after the first pass at fixed size.
            current = NavItem.Home; nav.Close(); nav.Minimized = false;
            windowOrigin = Vector2.Zero; wide = false; active = false;
            nav.Area = Array.FindIndex(Areas, z => z.Id == "lotto");
            width = 1186; height = 746; view.Calm = false;
            io.AddMousePosEvent(-999, -999);
            Settle();
            for (int i = 0; i < 150; i++) Frame();
            int warm = Render.Uploads;
            for (int i = 0; i < 150; i++) Frame();
            Check(Render.Uploads == warm, "re-upload on warmed map: " + (Render.Uploads - warm));
            Console.WriteLine("Sharp art: 236 resources, no repeat uploads across 150 warm guide frames.");
            Console.WriteLine($"Passed {count} assertions in {frames} frames, {interactions} clicks. Native targets 28 + debug, 7 areas, 24 district links, 9 widths in 2 layouts. Textures used {Render.Drawn}.");
        }
        finally { Render.Release(); ImGui.DestroyContext(context); }
    }
}
