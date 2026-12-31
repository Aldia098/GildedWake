using Dalamud.Bindings.ImGui;
using FFXIVClientStructs.FFXIV.Client.Game;
using Saucy.Arcade;
using Saucy.JumboCactpot;
using Saucy.KeyboundBrawler;
using Saucy.Resources.Core;
using Saucy.Resources.Dependencies;
using Saucy.Resources.Games;
using Saucy.Resources.Triad;
using System;
namespace Saucy;

public unsafe partial class PluginUI
{
    private void DrawStarryArcade(Page page, string key, BetweenGatesActivity activity, GoldSaucerArcadeMachine machine)
    {
        var run = page.Switch!;
        bool playing = ArrivalSession.Playing(key);
        bool started = !playing && run.IsOn();
        bool armed = ArrivalSession.Armed(key);
        var settings = GoldSaucerArcadeRunSession.GetSettings(machine);
        var queue = C.GoldSaucerGates.BetweenGatesGames;
        var log = C.SessionStats;
        var (games, mgp) = machine switch
        {
            GoldSaucerArcadeMachine.Cuff => (log.CuffGamesPlayed, log.CuffMGP),
            GoldSaucerArcadeMachine.Miner => (log.MinerGamesPlayed, log.MinerMGP),
            GoldSaucerArcadeMachine.Limb => (log.LimbGamesPlayed, log.LimbMGP),
            GoldSaucerArcadeMachine.Striker => (log.StrikerGamesPlayed, log.StrikerMGP),
            GoldSaucerArcadeMachine.Toss => (log.TossGamesPlayed, log.TossMGP),
            _ => (log.PawGamesPlayed, log.PawMGP)
        };
        var record = games == 0 ? "本次还没有记录。完成游戏后可在这里查看结果。" : $"本次已玩 {games:N0} 局    获得 {mgp:N0} 金碟币";
        int count = Math.Clamp(settings.MatchCount, 1, GoldSaucerRunSettingsUi.MaxCount);
        Action? adjustments = machine switch
        {
            GoldSaucerArcadeMachine.Limb => P.LimbManager.DrawAdjustments,
            GoldSaucerArcadeMachine.Miner => P.MinerManager.DrawAdjustments,
            _ => null
        };
        var card = new ArcadeCard(page.Item, armed, playing, started, queue.Exists(e => e.Game == activity),
            settings.PlayXTimes, count, GoldSaucerRunSettingsUi.MaxCount, record, started ? RunProgress(page.Item)?.Text : null);
        var result = _view!.Arcade(card,
            (limited, amount) => GoldSaucerRunSettingsUi.ChangeGuideCount(machine, limited, amount),
            () => GoldSaucerRunSettingsUi.DrawGuideLimits(machine), adjustments);
        // Debug tools are additive. Enabling them must not switch the cabinet back to the old layout.
        if (C.ShowDebugUi && ImGui.CollapsingHeader($"{CoreStrings.Debug}###CabinetDebug{machine}"))
        {
            _view.Section("CabinetDebug", 285, () =>
            {
                if (machine == GoldSaucerArcadeMachine.Limb) P.LimbManager.DrawDebug();
                else if (machine == GoldSaucerArcadeMachine.Miner) P.MinerManager.DrawDebug();
                else ArcadePlayer.Find(machine)?.DrawDebug();
            });
        }
        switch (result)
        {
            case GameButton.Arrival:
                ArrivalSession.Set(key, !armed);
                break;
            case GameButton.StartStop:
                // The stepper updates both the durable count and the legacy draft. Never
                // replace a loaded value with a draft that has not been edited this session.
                if (started || !armed) run.Set(!started);
                break;
            case GameButton.Enroll:
                queue.Add(new() { Game = activity, Goal = settings.PlayXTimes ? count : 0 });
                C.Save();
                break;
        }
    }

    private static void DrawArcadePanel(GoldSaucerArcadeMachine machine)
    {
        var player = ArcadePlayer.Find(machine)!;
        if (C.ShowDebugUi)
        {
            SaucyWidgets.Tabs($"###Arcade{machine}",
                ($"{CoreStrings.Main}###SaucyArcadeMain{machine}", player.DrawSettings),
                ($"{CoreStrings.Debug}###SaucyArcadeDebug{machine}", player.DrawDebug));
        }
        else
        {
            player.DrawSettings();
        }
    }

    private void DrawLimbPanel()
    {
        if (C.ShowDebugUi)
        {
            SaucyWidgets.Tabs("###Limb",
                ($"{CoreStrings.Main}###SaucyLimbMain", P.LimbManager.DrawSettings),
                ($"{CoreStrings.Debug}###SaucyLimbDebug", P.LimbManager.DrawDebug));
        }
        else
        {
            P.LimbManager.DrawSettings();
        }
    }

    private void DrawMinerPanel()
    {
        if (C.ShowDebugUi)
        {
            SaucyWidgets.Tabs("###Miner",
                ($"{CoreStrings.Main}###SaucyMinerMain", P.MinerManager.DrawSettings),
                ($"{CoreStrings.Debug}###SaucyMinerDebug", P.MinerManager.DrawDebug));
        }
        else
        {
            P.MinerManager.DrawSettings();
        }
    }

    private static void DrawSliceIsRightPanel()
    {
        SaucyTheme.DrawSection(GamesStrings.Options, null, () =>
        {
            ImGui.TextWrapped(GamesStrings.DrawsSliceAndAoEMarkersDuringTheGATE);
            var autoMove = C.GoldSaucerGates.SliceIsRightAutoMovement;
            if (Widgets.SwitchRow("自动避让", ref autoMove))
            {
                C.GoldSaucerGates.SliceIsRightAutoMovement = autoMove;
                C.Save();
            }

            if (autoMove)
                ImGui.TextWrapped("识别竹筒与冲撞范围，向附近的安全位置移动。按方向键接管本场。");
        });

    }

    private static void DrawWindBlowsPanel()
    {
        SaucyTheme.DrawSection(GamesStrings.Options, null, () =>
        {
            ImGui.TextWrapped(GamesStrings.ShowsTheStatisticalSafeSpotDuringTheGATE);
            var autoMove = C.GoldSaucerGates.WindBlowsAutoMovement;
            if (Widgets.SwitchRow(GamesStrings.AutomaticMovement, ref autoMove))
            {
                C.GoldSaucerGates.WindBlowsAutoMovement = autoMove;
                C.Save();
            }

            if (autoMove)
            {
                ImGui.TextWrapped(GamesStrings.PathfindsYouOntoTheSafeSpotWhileYouAreOffIt);
            }
        });

    }

    private static void DrawAirForcePanel() =>
        SaucyTheme.DrawSection(GamesStrings.Options, null, static () => ImGui.TextWrapped(
            GamesStrings.RunsAutomaticallyWhenEnabledPlaysTheAirForceOneRideShootingM));

    private static void DrawKeyboundBrawlerPanel()
    {
        SaucyTheme.DrawSection(GamesStrings.Options, null, DrawKeyboundBrawlerPanelBody);
    }

    private static void DrawKeyboundBrawlerPanelBody()
    {
        var openAutomatically = C.KeyboundBrawlerOpenAutomatically;
        if (Widgets.CheckRow(GamesStrings.OpenWindowWhenAMatchStarts, ref openAutomatically))
        {
            C.KeyboundBrawlerOpenAutomatically = openAutomatically;
            C.Save();
        }

        if (!UsingGuide || !ArrivalSession.Armed(ModuleNames.KeyboundBrawler))
            DrawKeyboundQueueOptions();

        DrawKeyboundTypingOptions();
    }

    private static void DrawKeyboundQueueOptions()
    {
        var autoQueue = KeyboundBrawlerAutomation.KeyboundBrawlerAutoQueue;
        if (Widgets.SwitchRow(GamesStrings.EnableAutoQueue, ref autoQueue))
        {
            KeyboundBrawlerAutomation.KeyboundBrawlerAutoQueue = autoQueue;
        }

        if (autoQueue)
        {
            ImGui.TextDisabled(Loc.T(KeyboundBrawlerAutomation.BrawlerStatus));
        }

        DrawKeyboundBrawlerStopConditions();

        var requeueDelay = C.KeyboundBrawlerRequeueDelaySeconds;
        if (Widgets.NumberRow(GamesStrings.DelayBeforeNextQueueSeconds, ref requeueDelay, 0, GoldSaucerRunSettingsUi.MaxCount))
        {
            C.KeyboundBrawlerRequeueDelaySeconds = requeueDelay;
            C.Save();
        }
    }

    private static void DrawKeyboundTypingOptions()
    {
        var min = C.KeyboundBrawlerMinMsPerCharacter;
        if (Widgets.NumberRow(GamesStrings.MinimumTypingTimePerCharacterMs, ref min, 100, 2000))
        {
            C.KeyboundBrawlerMinMsPerCharacter = min;
            C.KeyboundBrawlerMaxMsPerCharacter = Math.Clamp(C.KeyboundBrawlerMaxMsPerCharacter, C.KeyboundBrawlerMinMsPerCharacter, 2000);
            C.Save();
        }

        var max = C.KeyboundBrawlerMaxMsPerCharacter;
        if (Widgets.NumberRow(GamesStrings.MaximumTypingTimePerCharacterMs, ref max, C.KeyboundBrawlerMinMsPerCharacter, 2000))
        {
            C.KeyboundBrawlerMaxMsPerCharacter = max;
            C.Save();
        }

        if (KeyboundBrawlerAutomation.ScanFailed)
        {
            ImGui.TextDisabled(GamesStrings.ThisGameVersionIsNotSupportedByTheCurrentActionSignature);
        }

        const string phrase = "An Unforgettable Night";
        ImGui.TextDisabled(Loc.Format(GamesStrings.TypingXTakesXToXSeconds,
            phrase,
            C.KeyboundBrawlerMinMsPerCharacter * phrase.Length / 1000f,
            C.KeyboundBrawlerMaxMsPerCharacter * phrase.Length / 1000f));
    }

    private static void DrawKeyboundBrawlerStopConditions()
    {
        var stopAtCap = C.KeyboundBrawlerStopAtMgcCap;
        var inventory = InventoryManager.Instance();
        var owned = inventory == null ? null : $"({inventory->GetInventoryItemCount(KeyboundBrawlerAutomation.MgcItemId, false, false, false)})";
        if (Widgets.CheckRow(Loc.Format(GamesStrings.StopAtTheMGCCapOfX, KeyboundBrawlerAutomation.MgcCap), ref stopAtCap, warning: owned))
        {
            C.KeyboundBrawlerStopAtMgcCap = stopAtCap;
            C.Save();
        }

        DrawBrawlerMatchCount();
        if (C.KeyboundBrawlerPlayXTimes)
        {
            ImGui.TextDisabled(Loc.Format(TriadStrings.MatchesLeftThisSessionX, KeyboundBrawlerAutomation.RemainingMatches));
        }
    }

    private static void DrawBrawlerMatchCount()
    {
        var playXTimes = C.KeyboundBrawlerPlayXTimes;
        if (Widgets.CheckRow(TriadStrings.FixedMatchCount, ref playXTimes))
        {
            C.KeyboundBrawlerPlayXTimes = playXTimes;
            C.Save();
        }

        if (!playXTimes)
        {
            return;
        }

        var count = Math.Max(1, C.KeyboundBrawlerMatchCount);
        if (Widgets.NumberRow(TriadStrings.HowManyTimes, ref count, 1, GoldSaucerRunSettingsUi.MaxCount))
        {
            C.KeyboundBrawlerMatchCount = count;
            C.Save();
        }
    }

    private static void DrawMiniCactpotPanel() =>
        SaucyTheme.DrawSection(GamesStrings.Options, null, static () => ImGui.TextWrapped(
            GamesStrings.PlaysMiniCactpotAutomaticallyWhenYouOpenTheDailyScratcherAtT));

    private static void DrawJumboCactpotPanel()
    {
        SaucyTheme.DrawSection(GamesStrings.Options, null, DrawJumboCactpotPanelBody);
    }

    private static void DrawJumboCactpotPanelBody()
    {
        ImGui.TextWrapped(GamesStrings.UseSaucyJumboGoOrTalkToTheCactpotCashierYourself);

        ImGui.Spacing();
        ImGui.TextUnformatted(GamesStrings.NumberSelection);
        var numberMode = C.JumboCactpot.NumberMode;
        var save = false;
        if (Widgets.Radio(GamesStrings.Random, numberMode == JumboCactpotNumberMode.Random))
        {
            numberMode = JumboCactpotNumberMode.Random;
            save = true;
        }

        ImGui.SameLine();
        if (Widgets.Radio(GamesStrings.SpecificNumbers, numberMode == JumboCactpotNumberMode.Specific))
        {
            numberMode = JumboCactpotNumberMode.Specific;
            save = true;
        }

        if (save)
        {
            C.JumboCactpot.NumberMode = numberMode;
            C.Save();
        }

        var specificEnabled = numberMode == JumboCactpotNumberMode.Specific;
        if (!specificEnabled)
        {
            ImGui.BeginDisabled();
        }

        var ticket1 = C.JumboCactpot.Ticket1Number;
        var ticket2 = C.JumboCactpot.Ticket2Number;
        var ticket3 = C.JumboCactpot.Ticket3Number;
        save |= DrawJumboTicketNumberField(GamesStrings.Ticket1100MGP, ref ticket1);
        save |= DrawJumboTicketNumberField(GamesStrings.Ticket2150MGP, ref ticket2);
        save |= DrawJumboTicketNumberField(GamesStrings.Ticket3200MGP, ref ticket3);
        if (save)
        {
            C.JumboCactpot.Ticket1Number = ticket1;
            C.JumboCactpot.Ticket2Number = ticket2;
            C.JumboCactpot.Ticket3Number = ticket3;
        }

        if (!specificEnabled)
        {
            ImGui.EndDisabled();
        }

        if (save)
        {
            C.Save();
        }

        if (specificEnabled)
        {
            ImGui.TextDisabled(GamesStrings.LeaveATicketBlankToRandomizeThatPurchase);
        }
    }

    private static bool DrawJumboTicketNumberField(string label, ref string value)
    {
        var buffer = value ?? string.Empty;
        if (buffer.Length > 4)
        {
            buffer = buffer[..4];
        }

        if (!ImGui.InputText(label, ref buffer, 4, ImGuiInputTextFlags.CharsDecimal))
        {
            return false;
        }

        buffer = buffer.Trim();
        if (string.Equals(buffer, value, StringComparison.Ordinal))
        {
            return false;
        }

        value = buffer;
        return true;
    }

    private static BannerInfo BuildBannerInfo()
    {
        var im = InventoryManager.Instance();
        var mgp = im != null ? (int)im->GetGoldSaucerCoin() : 0;

        string status;
        if (RescueSession.Active)
        {
            status = "小雏鸟的营救者";
        }
        else if (LeapSession.Active)
        {
            status = "自动跳跳乐";
        }
        else if (GoldSaucerGateRunner.IsRunning)
        {
            status = GoldSaucerGateRunner.PlaysTournamentsOnly ? ModuleDisplayNames.TripleTriad : ModuleDisplayNames.GateRunner;
        }
        else if (ArrivalSession.Playing(ModuleNames.TripleTriad) || TriadRunSession.ModuleEnabled || TriadBattlehallCup.IsRunning || TriadCardTour.IsRunning)
        {
            status = ModuleDisplayNames.TripleTriad;
        }
        else if (ArrivalSession.Playing(ModuleNames.KeyboundBrawler) || GoldSaucerGameActivity.IsBrawlerSessionActive())
        {
            status = ModuleDisplayNames.KeyboundBrawler;
        }
        else if (ChocoboRacing.ChocoboRacingSession.IsEnabled)
        {
            status = ModuleDisplayNames.ChocoboRacing;
        }
        else if (ArrivalSession.Playing(ModuleNames.Mahjong) || Mahjong.MahjongSession.IsEnabled)
        {
            status = ModuleDisplayNames.Mahjong;
        }
        else if (ArcadePlayer.FindEnabled() is { } player)
        {
            status = GoldSaucerArcadeMachineHelper.GetDisplayName(player.Machine);
        }
        else if (GoldSaucerArcadeMachineHelper.IsEnabled(GoldSaucerArcadeMachine.Limb))
        {
            status = ModuleDisplayNames.OutOnALimb;
        }
        else if (GoldSaucerArcadeMachineHelper.IsEnabled(GoldSaucerArcadeMachine.Miner))
        {
            status = ModuleDisplayNames.FinerMiner;
        }
        else if (C.IsModuleEnabled(ModuleNames.SliceIsRight) && (!UsingGuide || ArrivalSession.Playing(ModuleNames.SliceIsRight)))
        {
            status = ModuleDisplayNames.SliceIsRight;
        }
        else if (C.IsModuleEnabled(ModuleNames.AnyWayTheWindBlows) && (!UsingGuide || ArrivalSession.Playing(ModuleNames.AnyWayTheWindBlows)))
        {
            status = ModuleDisplayNames.AnyWayTheWindBlows;
        }
        else if (C.IsModuleEnabled(ModuleNames.AirForceOne) && (!UsingGuide || ArrivalSession.Playing(ModuleNames.AirForceOne)))
        {
            status = ModuleDisplayNames.AirForceOne;
        }
        else if (C.IsModuleEnabled(ModuleNames.MiniCactpot) && (!UsingGuide || ArrivalSession.Playing(ModuleNames.MiniCactpot)))
        {
            status = ModuleDisplayNames.MiniCactpot;
        }
        else if (C.IsModuleEnabled(ModuleNames.JumboCactpot) && (!UsingGuide || ArrivalSession.Playing(ModuleNames.JumboCactpot)))
        {
            status = ModuleDisplayNames.JumboCactpot;
        }
        else
        {
            status = ModuleDisplayNames.Idle;
        }

        var sessionDelta = C.SessionStats.MGPWon + C.SessionStats.CuffMGP + C.SessionStats.LimbMGP + C.SessionStats.MinerMGP +
                           C.SessionStats.StrikerMGP + C.SessionStats.TossMGP + C.SessionStats.PawMGP +
                           C.SessionStats.AirForceMGP + C.SessionStats.BrawlerMGP + C.SessionStats.TournamentMGP;

        return new()
        {
            Mgp = mgp, SessionDelta = sessionDelta, ModuleStatus = status
        };
    }
}
