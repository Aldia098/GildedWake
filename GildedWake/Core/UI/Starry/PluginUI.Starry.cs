using Dalamud.Bindings.ImGui;
using Dalamud.Interface.ManagedFontAtlas;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Utility.Raii;
using Saucy.ChocoboBreeding;
using Saucy.ChocoboRacing;
using Saucy.JumboCactpot;
using Saucy.KeyboundBrawler;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.InteropServices;
using RaceChocoboManager = FFXIVClientStructs.FFXIV.Client.Game.RaceChocoboManager;

namespace Saucy;

public unsafe partial class PluginUI
{
    private readonly StarNavigation _stars = new();
    private readonly Dictionary<string, ISharedImmediateTexture> _starTextures = [];
    private readonly GuidePixels _pixels = new(static (w, h, rgba) =>
    {
        var texture = Svc.Texture.CreateFromRaw(RawImageSpecification.Rgba32(w, h),
            MemoryMarshal.AsBytes(rgba), "GildedWake guide");
        return (texture.Handle, texture);
    });
    private bool _fallbackArt;
    private StarryView? _view;
    private RaceReading? _guideReading;
    private bool _sized;
    private bool _scrollTop;
    private IFontHandle? _guideFont;
    private readonly Dictionary<int, IFontHandle> _displayFonts = [];
    private int _fontChoice = -1;
    private static float GuideScale => GuideMetrics.Scale(Dalamud.Interface.Utility.ImGuiHelpers.GlobalScale, C.GuideScale);

    // Capture the choice, never mutable game state, on the atlas builder thread. The compact
    // display subset prevents duplicating the full Chinese character set at every text size.
    private static IFontHandle LoadGuideFont(int logical, int choice) =>
        Svc.PluginInterface.UiBuilder.FontAtlas.NewDelegateFontHandle(atlas => atlas.OnPreBuild(toolkit =>
        {
            string resource = logical == 16 ? "Starry.Guide.ttf" : "Starry.GuideDisplay.ttf";
            using var stream = typeof(PluginUI).Assembly.GetManifestResourceStream(resource)
                ?? throw new InvalidOperationException("Missing embedded typeface " + resource);
            var config = new SafeFontConfig
            {
                SizePx = GuideMetrics.Pixels(logical, GuideMetrics.Scale(toolkit.Scale, choice)),
                PixelSnapH = logical == 16, OversampleH = 1, OversampleV = 1,
                RasterizerMultiply = GuideMetrics.InkWeight(logical),
                GlyphRanges = [.. GuideFontRanges]
            };
            var face = toolkit.AddFontFromStream(stream, config, true, $"Guide{logical}");
            toolkit.SetFontScaleMode(face, FontScaleMode.UndoGlobalScale);
        }));

    private IFontHandle GuideBody()
    {
        int choice = C.GuideScale;
        if (_guideFont != null && _fontChoice == choice) return _guideFont;
        DisposeGuideFont();
        _fontChoice = choice;
        foreach (int logical in GuideMetrics.DisplaySizes)
            _displayFonts.Add(logical, LoadGuideFont(logical, choice));
        return _guideFont = LoadGuideFont(16, choice);
    }

    internal void DisposeGuideFont()
    {
        _pixels.Dispose();
        _guideFont?.Dispose();
        _guideFont = null;
        foreach (var font in _displayFonts.Values) font.Dispose();
        _displayFonts.Clear();
    }

    private void PrepareStarryLayout()
    {
        if (_sized) return;
        float host = Dalamud.Interface.Utility.ImGuiHelpers.GlobalScale;
        int scale = GuideMetrics.Upgrade(C.GuideScale, host);
        if (scale != C.GuideScale)
        {
            C.GuideScale = scale;
            C.Save();
        }
        Size = new Vector2(1186, 746) * (GuideScale / host);
        _sized = true;
    }

    private void ResetStarryNavigation()
    {
        _stars.Minimized = false;
        _stars.Close();
        _scrollTop = true;
    }

    private void PaintStarry(string art, Vector2 min, Vector2 max, uint color, Vector2 uvMin, Vector2 uvMax, GuidePixels.Grid grid)
    {
        if (!ImGui.IsRectVisible(min, max)) return;
        if (!_fallbackArt)
        {
            try
            {
                if (_pixels.Draw(art, min, max, color, uvMin, grid)) return;
            }
            catch (Exception ex)
            {
                // Keep the controls usable even if the graphics device rejects a texture.
                _fallbackArt = true;
                Svc.Log.Warning(ex, "[夜航] 无法绘制像素图，已切换至备用贴图。");
            }
        }
        if (!_starTextures.TryGetValue(art, out var texture))
        {
            texture = Svc.Texture.GetFromManifestResource(typeof(PluginUI).Assembly, $"Starry.{art}.png");
            _starTextures[art] = texture;
        }
        // The provider owns the shared resource. The wrap is valid only for this frame.
        if (texture.TryGetWrap(out var wrap, out _))
            ImGui.GetWindowDrawList().AddImage(wrap.Handle, min, max, uvMin, uvMax, color);
    }

    private static GuideBird ReadGuideBird()
    {
        RaceChocobo.RequestIfMissing();
        if (!RaceChocobo.IsLoaded) return new("等待读取赛鸟资料", "", "", "", "", 0);
        return DescribeBird(RaceChocobo.ReadAdult());
    }

    private static GuideBird DescribeBird(GoalPlanner.Adult? bird)
    {
        var manager = RaceChocoboManager.Instance();
        if (manager == null || bird == null) return new("尚未登记赛鸟", "", "", "", "", 0);
        var exp = manager->ExperienceCurrent;
        var max = manager->ExperienceMax;
        bool finished = bird.Rank >= ChocoboBreedingPlan.MaxRank;
        var division = RaceClassName(manager->GetRating(), out _) ?? "级别待确认";
        var stain = RaceChocobo.FeatherColours.FirstOrDefault(row => row.RowId == bird.Stock.Colour);
        return new(ColourLabel(bird.Stock.Colour), $"G{bird.Stock.Pedigree}   Lv.{bird.Rank}", division,
            finished ? "已满级" : max > 0 ? $"{exp:N0} / {max:N0}" : "读取中",
            $"可训练 {RaceChocobo.Sessions} 次", finished ? 1f : max > 0 ? (float)exp / max : 0f,
            stain.RowId > 0 ? stain.Color & 0xffffffu : null);
    }

    private static GuideNote DescribeArea(string area)
    {
        var gates = C.GoldSaucerGates;
        var entries = gates.BetweenGatesGames;
        int Scheduled() => (gates.TourGates?.Count(ArrivalRules.Gate) ?? 0)
            + (gates.LeapOnTour ? 1 : 0) + (gates.RescueOnTour ? 1 : 0);
        string Toggle(bool value) => value ? "开启" : "关闭";
        return area switch
        {
            "arcade" => new("游乐机", "6 台", "已加入巡回", $"{entries.Select(x => BetweenGatesList.GetMachine(x.Game)).Where(x => x.HasValue).Distinct().Count()} / 6"),
            "triad" => new("自动选牌", Toggle(C.UseSimmedDeck), "已加入巡回", entries.Any(x => x.Game == BetweenGatesActivity.TripleTriad) ? "是" : "否"),
            "gate" => new(StarEnabled(NavItem.GateRunner) ? "巡回中" : "参加活动", $"{Scheduled()} 项", "空档项目", $"{entries.Count} 项"),
            "mahjong" => new("当前牌桌", (mahjongSources ??= MahjongSourceList()).FirstOrDefault(x => x.Id == MahjongCfg.Source).Name?.Replace("多玛方城战：", "") ?? "待确认",
                "停止条件", MahjongCfg.StopByTime ? $"{MahjongCfg.MinutesToPlay} 分钟" : $"{MahjongCfg.MatchCount} {(MahjongCfg.WinsOnly ? "次第一名" : "局")}"),
            "stage" => new("按键间隔", $"{C.KeyboundBrawlerMinMsPerCharacter}–{C.KeyboundBrawlerMaxMsPerCharacter} 毫秒", "自动排队", Toggle(KeyboundBrawlerAutomation.KeyboundBrawlerAutoQueue)),
            "lotto" => new("仙人微彩", Toggle(StarEnabled(NavItem.MiniCactpot)), "每周选号", C.JumboCactpot.NumberMode == JumboCactpotNumberMode.Random ? "随机" : "指定号码"),
            _ => new("", "", "", "")
        };
    }

    private void VisitStar(NavItem item)
    {
        if (item == NavItem.Debug && !C.ShowDebugUi) return;
        ResetStarryNavigation();
        deckSnapshot = null;
        ResetAfterStart();
        _stars.Select(item);
    }

    private NavItem InspectProgress()
    {
        var current = ReadRibbon(_view!.Race).Item;
        if (current != NavItem.Home) return current;
        foreach (var (key, session) in Sessions)
            if (session.IsOn()) return key;
        return NavItem.Home;
    }

    private void DrawStarry()
    {
        using var font = GuideBody().Push();
        var view = _view ??= new StarryView(_stars, PaintStarry);
        view.UseSize ??= logical => _displayFonts.TryGetValue(logical, out var face) && face.Available
            ? face.Push() : null;
        view.Calm = C.GuideReduceMotion;
        var current = _guideReading = ChocoboRacingSession.ReadRace();
        var course = ChocoboRacingSession.IsEnabled ? ChocoboRacingSession.Track : RaceCfg.Roulette;
        view.Race = view.Race.Read(Svc.ClientState.TerritoryType, (int)course,
            ChocoboRacingSession.IsEnabled, ChocoboRacingSession.Status == "Racing",
            ChocoboRacingSession.Settling, current?.Progress, current?.Finished == true);
        view.RacePosition = view.Race.Running ? ChocoboRaceDriver.CoursePosition : null;
        _stars.BeginFrame();
        if (_miniActive)
        {
            AdjustRibbonWidth(view.Ribbon(ReadRibbon(view.Race), _banner.Mgp, C.GuidePalette));
            if (_stars.CloseWindow) IsOpen = false;
            return;
        }
        view.RescuePose = RescueSession.Picture;
        view.RescueEast = RescueSession.East || !RescueSession.Working && RescueWorld.Read().Site == RescueSite.Colossus;
        int palette = Math.Clamp(C.GuidePalette, 0, 2);
        var pins = C.StarryPinned ??= [];
        bool active = ParkQuest.IsRunning || RetainerBellTrip.IsActive || _banner.ModuleStatus != ModuleDisplayNames.Idle || HasActiveSession();
        view.Header(_banner.Mgp, _banner.SessionDelta, _stars.Current == NavItem.Home, active, palette,
            active ? FormatStatus(_banner) : null, C.SessionStats, InspectProgress);
        if (_stars.CloseWindow) { IsOpen = false; return; }
        if (_stars.Minimized) CaptureRibbonAnchor();
        DrawMapProgress();
        if (ParkQuest.IsRunning) view.StatusLine($"任务引导　{ParkQuest.Status}");
        if (AutoRetainerPause.WaitingForPlayer) view.StatusLine("请手动处理雇员窗口，退出传唤铃后继续。");
        void DrawFooter()
        {
            var now = GoldSaucerGateTimeline.Now;
            var next = GoldSaucerGateTimeline.Current(now);
            string phase = next.State switch
            {
                TimelineState.Entry => "报名中",
                TimelineState.InProgress => "进行中",
                _ => "下一场"
            };
            long remaining = Math.Max(0, next.EndsAt - now);
            view.GuideFooter(phase, next.Gate.Name.Localized, $"{remaining / 60:00}:{remaining % 60:00}",
                StarEnabled(NavItem.GateRunner));
        }

        var selected = _stars.Current;
        var space = view.PageSpace(selected);
        using (var body = ImRaii.Child($"###StarBody{selected}", space, false,
                   view.PageFlags))
        {
            if (body)
            {
                if (_scrollTop)
                {
                    ImGui.SetScrollY(0);
                    _scrollTop = false;
                }
                if (selected == NavItem.Home)
                {
                    view.Guide(pins, StarEnabled, palette, C.PanoramicGuide, ReadGuideBird, DescribeArea, IsArmed);
                    if (view.InlineFooter) DrawFooter();
                }
                else
                {
                    view.Detail(selected, StarEnabled, palette);
                    DrawGuidePage(selected);
                }
            }
        }
        if (selected == NavItem.Home && !view.InlineFooter) DrawFooter();
        view.Directory(C.ShowDebugUi, StarEnabled, pins);
        // Applying the request after the child is closed prevents a click from reaching a new page.
        if (_stars.Stop) StopEverything();
        else if (_stars.ToggleTour)
        {
            var tour = Sessions[NavItem.GateRunner];
            tour.Set(!tour.IsOn());
            if (_stars.Current == NavItem.Home && tour.IsOn()) VisitStar(NavItem.GateRunner);
        }
        else if (_stars.Requested is { } item) VisitStar(item);
        if (_stars.PinsChanged) C.Save();
    }

    private long _printedSecond = -1;
    private int _printedMask;
    private GuideBill _printedBill;

    // A forecast of the next selected opening. Reading the bill does not start a tour.
    private GuideBill PrintTourBill()
    {
        var now = GoldSaucerGateTimeline.Now;
        int mask = ChosenEvents();
        if (_printedSecond == now && _printedMask == mask) return _printedBill;
        _printedSecond = now;
        _printedMask = mask;
        const int interval = GoldSaucerGateTimeline.SlotSeconds;
        long slot = (now / interval + 1) * interval;
        for (int i = 0; i < 6 && mask != 0; i++, slot += interval)
        {
            var next = GoldSaucerGateTimeline.Predict(slot);
            if (!GoldSaucerGateTimeline.IsShown(mask, next)) continue;
            var key = EventPage(next.Type);
            return _printedBill = new(key, slot - now);
        }
        return _printedBill = default;
    }

    private void DrawGuidePage(NavItem page)
    {
        switch (page)
        {
            case NavItem.ChocoboRacing: DrawGuideRace(); return;
            case NavItem.ChocoboBreeding:
                if (_view!.Race.InRace)
                {
                    _view.RaceScene();
                    if (_guideReading is { } race) _view.LiveMeters(race.Place, _view.Race.Percent, race.Stamina);
                }
                DrawStarryStable();
                return;
            case NavItem.Timeline: DrawTimelinePanel(); return;
            case NavItem.About: _view!.About(static url => ECommons.GenericHelpers.ShellStart(url)); return;
            case NavItem.Settings: DrawGuideSettings(); return;
            case NavItem.Stats: DrawStatsTab(); return;
            case NavItem.KeyboundBrawler: DrawTyping(page); return;
            case NavItem.Mahjong: DrawMahjong(page); return;
            case NavItem.MiniCactpot:
            case NavItem.JumboCactpot: DrawTickets(page); return;
            case NavItem.SliceIsRight:
            case NavItem.AnyWayTheWindBlows:
            case NavItem.AirForceOne: DrawGuideActivity(page); return;
            case NavItem.LeapOfFaith: DrawLeapPanel(page); return;
            case NavItem.Cliffhanger: DrawRescuePanel(page); return;
            case NavItem.CardTour:
            case NavItem.Deck:
            case NavItem.OpenTournament:
            case NavItem.BattlehallCup:
            case NavItem.TripleTriad: DrawStarryTriad(page); return;
            case NavItem.GateRunner: DrawStarryTour(); return;
            case NavItem.Debug: DrawDebugTab(); return;
        }
        if (ArrivalKey(page) is { } site && ArrivalRules.Machine(site)
            && Enum.TryParse<BetweenGatesActivity>(page.ToString(), out var activity)
            && BetweenGatesList.GetMachine(activity) is { } machine)
        {
            DrawStarryArcade(page, machine);
            return;
        }
    }
}
