using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using FFXIVClientStructs.FFXIV.Client.Game.GoldSaucer;
using Saucy.Framework;
using Saucy.IPC;
using Saucy.Resources.Core;
using System;
using System.Collections.Generic;
using System.Numerics;
namespace Saucy;

public unsafe partial class PluginUI : ThemedWindow
{
    private const long MapProgressDelayMs = 2_000;

    private long _mapBuildingSinceMs;
    private BannerInfo _banner;

    public PluginUI() : base("金碟夜航###GildedWakeWindow")
    {
        Flags |= GuideWindowFlags;
        ShowCloseButton = false;
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new(280, 240), MaximumSize = new(float.MaxValue, float.MaxValue)
        };
    }

    public void OpenForTriad()
    {
        VisitStar(NavItem.TripleTriad);
        IsOpen = true;
    }

    public void OpenForKeybound()
    {
        VisitStar(NavItem.KeyboundBrawler);
        IsOpen = true;
    }

    public void ToggleDebug()
    {
        C.ShowDebugUi = !C.ShowDebugUi;
        if (C.ShowDebugUi)
        {
            VisitStar(NavItem.Debug);
            IsOpen = true;
        }
        else if (_stars.Current == NavItem.Debug)
        {
            VisitStar(NavItem.Home);
        }
    }

    private bool _quietCorner;

    public override void PreDraw()
    {
        PrepareStarryLayout();
        PrepareRibbonWindow();
        if (!_miniActive)
        {
            // Manual guide scaling must not make the host's smallest window unusable.
            float ratio = Math.Max(1f, GuideScale / ImGuiHelpers.GlobalScale);
            SizeConstraints = new WindowSizeConstraints
            {
                MinimumSize = new Vector2(280, 240) * ratio, MaximumSize = new(float.MaxValue, float.MaxValue)
            };
        }
        base.PreDraw();

        var info = _banner = BuildBannerInfo();

        WindowName = _miniActive ? "金碟夜航###GildedWakeStarryRibbon"
            : $"金碟夜航  ·  {FormatStatus(info)}###GildedWakeStarryWindow";
        _quietCorner = !_miniActive;
        if (_quietCorner)
        {
            PushQuietCorner(GuideScale);
            _view?.MoveWindow(IsPinned);
        }
    }

    public override void PostDraw()
    {
        if (_quietCorner) PopQuietCorner();
        _quietCorner = false;
        base.PostDraw();
    }

    protected override void DrawContent() => DrawStarry();

    private void DrawMapProgress()
    {
        if (MappingTheRealm.MapProgress is not { } progress)
        {
            _mapBuildingSinceMs = 0;
            return;
        }

        if (_mapBuildingSinceMs == 0)
        {
            _mapBuildingSinceMs = Environment.TickCount64;
        }

        if (Environment.TickCount64 - _mapBuildingSinceMs < MapProgressDelayMs)
        {
            return;
        }

        _view!.StatusLine(Loc.Format(CoreStrings.PreparingTheZoneMapX, (int)(progress * 100)), progress);
    }

    private static int _benchmarkGames = 50;

    private void DrawDebugTab()
    {
        ImGuiLayout.DrawCollapsingSection(CoreStrings.GoldSaucerGate, "SaucyDebugGate", ImGuiTreeNodeFlags.DefaultOpen, () =>
        {
            if (GoldSaucerManager.Instance() != null && GoldSaucerManager.Instance()->CurrentGFateDirector != null)
            {
                var dir = GoldSaucerManager.Instance()->CurrentGFateDirector;
                ImGui.Text($"GateType: {dir->GateType}");
                ImGui.Text($"GatePositionType: {dir->GatePositionType}");
                ImGui.Text($"Flags: {dir->Flags}");
            }
            else
            {
                ImGui.TextDisabled(CoreStrings.NoActiveGateDirector);
            }

            ImGui.TextWrapped(GateDirectorLogger.Describe());
            var logging = GateDirectorLogger.Enabled;
            if (ImGui.Checkbox("Log changes to the Dalamud log###SaucyGateDirectorLog", ref logging))
            {
                GateDirectorLogger.SetEnabled(logging);
            }

            ImGui.TextDisabled("Lines start with [GateDirector]. Turn it off after the GATE.");
        });

        ImGuiLayout.DrawCollapsingSection(CoreStrings.TripleTriadSolver, "SaucyDebugTriadSolver", ImGuiTreeNodeFlags.None, () =>
        {
            ImGui.Checkbox("Play NPC matches with a guessed (generic) opponent deck###SaucyForceGeneric", ref TriadSession.ForceGenericOpponent);
            ImGui.SetNextItemWidth(120f * ImGuiHelpers.GlobalScale);
            ImGui.InputInt("Games per run###SaucyBenchGames", ref _benchmarkGames);
            _benchmarkGames = Math.Clamp(_benchmarkGames, 5, 500);
            ImGui.SetNextItemWidth(120f * ImGuiHelpers.GlobalScale);
            ImGui.SliderFloat("Guess leans to strong cards (0 = any card)###SaucyGenericBias", ref TriadGenericOpponent.StrengthBias, 0f, 5f, "%.1f");
            ImGui.SetNextItemWidth(120f * ImGuiHelpers.GlobalScale);
            ImGui.SliderInt("Guesses per move###SaucyGenericGuesses", ref TriadGenericOpponent.GuessesPerMove, 1, 8);

            var npc = TriadRun.lastGameNpc;
            var deck = TriadRun.LastMatchBlueDeck;
            using (ImRaii.Disabled(deck == null || TriadSolverBenchmark.Running))
            {
                if (ImGui.Button("Compare solvers on the hardest NPCs###SaucyBenchRun") && deck != null)
                {
                    TriadSolverBenchmark.Start(deck, _benchmarkGames);
                }
            }

            if (TriadSolverBenchmark.Running)
            {
                ImGui.SameLine();
                if (ImGui.Button("Cancel###SaucyBenchCancel"))
                {
                    TriadSolverBenchmark.CancelRequested = true;
                }
            }

            ImGui.SameLine();
            using (ImRaii.Disabled(npc == null || TriadSolverBenchmark.Running))
            {
                if (ImGui.Button("Build deck vs generic opponent###SaucyBenchBuild") && npc != null)
                {
                    TriadSolverBenchmark.BuildGenericDeck(npc, built => TriadRun.LastMatchBlueDeck = built);
                }
            }

            ImGui.TextWrapped(npc == null || deck == null
                ? "Play one match first: the comparison uses your hand from that match. Use your strongest deck."
                : $"Last NPC: {npc.Name}");
            if (!string.IsNullOrEmpty(TriadSolverBenchmark.Status))
            {
                ImGui.TextWrapped(TriadSolverBenchmark.Status);
            }
        });

        ImGuiLayout.DrawCollapsingSection("Mahjong", "SaucyDebugMahjong", ImGuiTreeNodeFlags.None, DrawMahjongDebug);

        ImGuiLayout.DrawCollapsingSection("Lord of Verminion", "SaucyDebugVerminion", ImGuiTreeNodeFlags.None, () =>
        {
            var logging = Verminion.VerminionCommandLogger.Enabled;
            if (ImGui.Checkbox("Log commands and actions to the Dalamud log###SaucyVerminionLog", ref logging))
            {
                Verminion.VerminionCommandLogger.SetEnabled(logging);
            }

            ImGui.TextDisabled("Lines start with [Verminion]. Turn it off after the match.");
            DrawVerminionDebug();
        });

        ImGuiLayout.DrawCollapsingSection(CoreStrings.TripleTriadNPCMenu, "SaucyDebugTriadMenu", ImGuiTreeNodeFlags.DefaultOpen, () =>
        {
            ImGui.Text($"Navigation active: {TriadMapNavigation.IsNavigationActive}");
            ImGui.Text($"Awaiting triad start: {TriadMapNavigation.IsAwaitingTriadStartDialog()}");

            var menuLines = new List<string>();
            SelectStringHelper.CollectTriadMenuDebugLines(menuLines);
            if (menuLines.Count == 0)
            {
                ImGui.TextDisabled(CoreStrings.NoSelectStringMenuOpen);
            }
            else
            {
                var listHeight = Math.Clamp(menuLines.Count * ImGui.GetTextLineHeightWithSpacing() + 8f, 60f, 200f);
                using var scroll = ImRaii.Child("##TriadMenuDebug", new(0, listHeight), true);
                if (scroll)
                {
                    foreach (var line in menuLines)
                    {
                        ImGui.TextUnformatted(line);
                    }
                }
            }
        });

    }
}
