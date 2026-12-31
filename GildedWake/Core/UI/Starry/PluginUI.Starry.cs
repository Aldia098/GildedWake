using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures;
using Dalamud.Interface.ManagedFontAtlas;
using Saucy.ChocoboRacing;
using Saucy.Framework;
using Dalamud.Interface.Utility.Raii;
using Saucy.Resources.Triad;
using Saucy.ChocoboBreeding;
using Saucy.JumboCactpot;
using Saucy.KeyboundBrawler;
using RaceChocoboManager = FFXIVClientStructs.FFXIV.Client.Game.RaceChocoboManager;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Saucy;

public unsafe partial class PluginUI
{
    private readonly StarNavigation _stars = new();
    private readonly Dictionary<string, ISharedImmediateTexture> _starTextures = [];
    private StarryView? _view;
    private StarryView? ActiveGuide => _useStarry ? _view : null;
    private RaceReading? _guideReading;
    private bool _useStarry;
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
        _guideFont?.Dispose();
        _guideFont = null;
        foreach (var font in _displayFonts.Values) font.Dispose();
        _displayFonts.Clear();
    }

    private static bool StarryLanguage => Resources.Localization.Current.TwoLetterISOLanguageName == "zh"
        && CanDraw("金碟游乐场");

    internal static bool UsingGuide => C.StarryLayout && StarryLanguage;

    private void PrepareStarryLayout()
    {
        // C, the language and the font atlas are not available during PluginUI construction.
        bool selected = UsingGuide;
        if (_useStarry == selected) return;
        EndRibbonWindow();
        if (selected) Flags |= GuideWindowFlags;
        else if (_useStarry) Flags &= ~GuideWindowFlags;
        ResetStarryNavigation();
        _useStarry = selected;
        ShowCloseButton = !selected; // Pixel headers provide their own close button, including the ribbon.
        Size = selected ? new Vector2(1186, 746) * (GuideScale / Dalamud.Interface.Utility.ImGuiHelpers.GlobalScale)
            : new Vector2(620, 610);
        Theme.SetPunishLook(selected ? SaucyLook.Starry : SaucyLook.Look);
    }

    private void ResetStarryNavigation()
    {
        _stars.Minimized = false;
        _stars.Close();
        _scrollTop = true;
        SaucyWidgets.TabToOpen = null;
    }

    private static void DrawStarryChoice()
    {
        if (!StarryLanguage) return;
        bool starry = C.StarryLayout;
        if (ImGui.Checkbox("使用金碟夜航导览图", ref starry))
        {
            C.StarryLayout = starry;
            C.Save();
        }
        ImGui.TextDisabled(starry ? "取消勾选可恢复原来的侧栏。" : "勾选后可按区域选择玩法。");
        if (starry)
        {
            bool panoramic = C.PanoramicGuide;
            if (ImGui.Checkbox("全景横幅（窄窗口自动切换）", ref panoramic))
            {
                C.PanoramicGuide = panoramic;
                C.Save();
            }
            bool calm = C.GuideReduceMotion;
            if (ImGui.Checkbox("减少动态效果（保留实时赛程）", ref calm))
            {
                C.GuideReduceMotion = calm;
                C.Save();
            }
            int size = Math.Clamp(C.GuideScale, 0, GuideMetrics.Options.Length - 1);
            ImGui.SetNextItemWidth(Math.Min(ImGui.GetContentRegionAvail().X * .65f, ImGui.GetFontSize() * 15));
            if (ImGui.Combo("导览图大小", ref size, GuideMetrics.Options, GuideMetrics.Options.Length))
            {
                C.GuideScale = size;
                C.Save();
            }
            int palette = Math.Clamp(C.GuidePalette, 0, 2);
            string[] choices = ["夜幕金", "孔雀绿", "暮星紫"];
            ImGui.SetNextItemWidth(Math.Min(ImGui.GetContentRegionAvail().X * .65f, ImGui.GetFontSize() * 15));
            if (ImGui.Combo("导览图配色", ref palette, choices, choices.Length))
            {
                C.GuidePalette = palette;
                C.Save();
            }
        }
        ImGui.Spacing();
    }

    private void PaintStarry(string art, Vector2 min, Vector2 max, uint color, Vector2 uvMin, Vector2 uvMax)
    {
        if (!ImGui.IsRectVisible(min, max)) return;
        if (!_starTextures.TryGetValue(art, out var texture))
        {
            texture = Svc.Texture.GetFromManifestResource(typeof(PluginUI).Assembly, $"Starry.{art}.png");
            _starTextures[art] = texture;
        }
        // The provider owns the shared resource. The wrap is valid only for this frame.
        if (texture.TryGetWrap(out var wrap, out _))
            ImGui.GetWindowDrawList().AddImage(wrap.Handle, min, max, uvMin, uvMax, color);
    }

    private static GameSwitch? StarSwitch(NavItem item) => item switch
    {
        NavItem.Deck => null,
        NavItem.ChocoboBreeding => BreedingTile.Switch,
        NavItem.CardTour or NavItem.OpenTournament or NavItem.BattlehallCup => TriadTiles.First(x => x.Item == item).Switch,
        _ => Pages.First(x => x.Item == item).Switch
    };

    private static bool StarEnabled(NavItem item) => StarSwitch(item)?.IsOn() == true ||
        ArrivalKey(item) is { } site && ArrivalSession.Armed(site);

    private static bool ActualRun(Page page)
    {
        if (ArrivalKey(page.Item) is { } key)
        {
            if (ArrivalRules.Listener(key)) return ArrivalSession.Armed(key) && ArrivalSession.Playing(key);
            if (ArrivalSession.Playing(key)) return true;
        }
        return page.Switch?.IsOn() == true;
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

    private static string DeckTab => $"{TriadStrings.Deck}###SaucyTriadDeck";

    private void VisitStar(NavItem item)
    {
        if (item == NavItem.Debug && !C.ShowDebugUi) return;
        ResetStarryNavigation();
        _selectedNav = _stars.Select(item);
        if (!_useStarry) SaucyWidgets.TabToOpen = TabFor(item, RaceTab, BreedingTab, TriadPlayTab, DeckTab);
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
        _stars.BeginFrame();
        if (_miniActive)
        {
            AdjustRibbonWidth(view.Ribbon(ReadRibbon(view.Race)));
            if (_stars.CloseWindow) IsOpen = false;
            return;
        }
        view.RescuePose = RescueSession.Picture;
        view.RescueEast = RescueSession.East || !RescueSession.Working && RescueWorld.Read().Site == RescueSite.Colossus;
        int palette = Math.Clamp(C.GuidePalette, 0, 2);
        var pins = C.StarryPinned ??= [];
        bool wasMenu = _stars.Library;
        bool active = ParkQuest.IsRunning || RetainerBellTrip.IsActive || _banner.ModuleStatus != ModuleDisplayNames.Idle || BreedingTile.Switch!.IsOn()
            || Pages.Any(ActualRun);
        view.Header(_banner.Mgp, _banner.SessionDelta, !_stars.Library && _selectedNav == NavItem.Home, active, palette,
            active ? FormatStatus(_banner) : null);
        if (_stars.CloseWindow) { IsOpen = false; return; }
        if (_stars.Minimized) CaptureRibbonAnchor();
        DrawMapProgress();
        if (ParkQuest.IsRunning) ImGui.TextWrapped($"任务引导　{ParkQuest.Status}");
        if (AutoRetainerPause.WaitingForPlayer) ImGui.TextWrapped("请手动处理雇员窗口，退出传唤铃后继续。");
        var selected = _stars.Selected(_selectedNav);
        var space = view.PageSpace(selected);
        using (var body = ImRaii.Child(_stars.Library ? "###StarLibrary" : $"###StarBody{selected}", space, false,
                   view.PageFlags(selected)))
        {
            if (body)
            {
                if (_scrollTop || (!wasMenu && _stars.Library))
                {
                    ImGui.SetScrollY(0);
                    _scrollTop = false;
                }
                if (_stars.Library)
                {
                    view.Directory(C.ShowDebugUi, StarEnabled, pins);
                }
                else if (_selectedNav == NavItem.Home)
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
                    view.Guide(pins, StarEnabled, palette, C.PanoramicGuide, ReadGuideBird, DescribeArea);
                    view.GuideFooter(phase, next.Gate.Name.Localized, $"{remaining / 60:00}:{remaining % 60:00}",
                        StarEnabled(NavItem.GateRunner));
                }
                else
                {
                    var page = Pages.First(p => p.Item == _selectedNav);
                    view.Detail(selected, StarEnabled, palette);
                    DrawGuidePage(page);
                }
            }
        }
        // Applying the request after the child is closed prevents a click from reaching a new page.
        if (_stars.Stop) StopEverything();
        else if (_stars.ToggleTour)
        {
            var tour = Pages.First(static x => x.Item == NavItem.GateRunner).Switch!;
            tour.Set(!tour.IsOn());
        }
        else if (_stars.Requested is { } item) VisitStar(item);
        if (_stars.PinsChanged) C.Save();
    }

    private void DrawStarControls(Page page)
    {
        if (ArrivalKey(page.Item) is { } key)
        {
            bool armed = ArrivalSession.Armed(key);
            bool listener = ArrivalRules.Listener(key);
            // Keep the stop button accessible when an explicit run is already underway.
            bool started = !listener && !ArrivalSession.Playing(key) && page.Switch?.IsOn() == true;
            if (!started)
            {
                if (_view!.ArrivalSwitch(key, armed, armed && ArrivalSession.Playing(key), StarNavigation.Find(page.Item).Label))
                    ArrivalSession.Set(key, !armed);
                if (listener || armed) return;
            }
        }
        if (page.HeaderSwitch is not { } run) return;
        bool on = run.IsOn();
        string label = on ? "停止" : "主动开始";
        if (_view!.MainButton("Run" + page.Item, $"{label} · {StarNavigation.Find(page.Item).Label}", on))
        {
            if (!on) run.CommitDraft?.Invoke();
            run.Set(!on);
        }
        if (run.Help != null) SaucyTheme.TextDisabledWrapped(Loc.T(run.Help));
        if (on && RunProgress(page.Item) is { } progress)
        {
            ImGui.TextUnformatted(progress.Text);
            _view!.TaskGauge(progress.Done);
        }
        else if (!on && page.Subtitle != null) SaucyTheme.TextDisabledWrapped(Loc.T(page.Subtitle));
        ImGui.Spacing();
    }

    private long _printedSecond = -1;
    private int _printedMask;
    private GuideBill _printedBill;

    // A forecast of the next selected opening. Reading the bill does not start a tour.
    private GuideBill PrintTourBill()
    {
        var now = GoldSaucerGateTimeline.Now;
        int mask = 0;
        for (int i = 0; i < GoldSaucerGateTimeline.GateTypes.Length; i++)
            if (GoldSaucerGateRunner.IsChosen(GoldSaucerGateTimeline.GateTypes[i])) mask |= 1 << i;
        if (_printedSecond == now && _printedMask == mask) return _printedBill;
        _printedSecond = now;
        _printedMask = mask;
        const int interval = GoldSaucerGateTimeline.SlotSeconds;
        long slot = (now / interval + 1) * interval;
        for (int i = 0; i < 6 && mask != 0; i++, slot += interval)
        {
            var next = GoldSaucerGateTimeline.Predict(slot);
            if (!GoldSaucerGateTimeline.IsShown(mask, next)) continue;
            var key = next.Type switch
            {
                Framework.Module.GateType.SliceIsRight => NavItem.SliceIsRight,
                Framework.Module.GateType.AnyWayTheWindBlows => NavItem.AnyWayTheWindBlows,
                Framework.Module.GateType.AirForceOne => NavItem.AirForceOne,
                Framework.Module.GateType.LeapOfFaith => NavItem.LeapOfFaith,
                Framework.Module.GateType.Cliffhanger => NavItem.Cliffhanger,
                _ => NavItem.Timeline
            };
            return _printedBill = new(key, slot - now);
        }
        return _printedBill = default;
    }

    private void DrawGuidePage(Page page)
    {
        if (page.Item == NavItem.ChocoboRacing)
        {
            if (_stars.Selected(page.Item) == NavItem.ChocoboBreeding)
            {
                if (_view!.Race.InRace)
                {
                    _view.RaceScene();
                    if (_guideReading is { } race) _view.LiveMeters(race.Place, _view.Race.Percent, race.Stamina);
                }
                DrawStarryStable();
                return;
            }
            if (!ChocoboRacingSession.IsEnabled)
            {
                if (BreedingRun.IsRunning || StableErrand.IsRunning || PermissionDiscard.IsRunning ||
                    GoldSaucerGateRunner.Owns(ModuleNames.ChocoboRacing))
                    BesideScene(NavItem.ChocoboRacing, DrawChocoboRacingPanel);
                else DrawStarryRaceSetup();
                return;
            }
            _view!.RaceScene();
            DrawChocoboRacingPanel();
            return;
        }
        if (page.Item == NavItem.TripleTriad || page.Item == NavItem.Debug)
        {
            DrawPanel();
            return;
        }
        if (ArrivalKey(page.Item) is { } site && ArrivalRules.Machine(site)
            && Enum.TryParse<BetweenGatesActivity>(page.Item.ToString(), out var activity)
            && BetweenGatesList.GetMachine(activity) is { } machine)
        {
            DrawStarryArcade(page, site, activity, machine);
            return;
        }
        if (page.Item == NavItem.GateRunner)
        {
            DrawStarryTour();
            return;
        }
        BesideScene(page.Item, () =>
        {
            if (page.Item == NavItem.Settings)
            {
                DrawThemeDots(Widgets.TitleWidth("界面配色"));
                Widgets.Title("界面配色", SaucyTheme.SectionTitle);
            }
            DrawStarControls(page);
            DrawPanel();
        });
    }

    private void BesideScene(NavItem key, Action body) => _view!.BesideScene(key, body);

    private void DrawStarryTriad()
    {
        var key = _stars.Selected(NavItem.TripleTriad);
        BesideScene(key, () =>
        {
            switch (key)
            {
                case NavItem.Deck: TriadSettingsUi.DrawDeck(); break;
                case NavItem.CardTour: TriadSettingsUi.DrawCardTourBody(); break;
                case NavItem.OpenTournament: TriadSettingsUi.DrawTournamentBody(); break;
                case NavItem.BattlehallCup: TriadSettingsUi.DrawBattlehallCupBody(); break;
                default:
                    DrawStarControls(Pages.First(static p => p.Item == NavItem.TripleTriad));
                    TriadSettingsUi.DrawMatchesOnly();
                    break;
            }
        });
    }
}
