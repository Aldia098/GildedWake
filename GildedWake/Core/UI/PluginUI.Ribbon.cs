using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using Saucy.Arcade;
using Saucy.Cactpot;
using Saucy.ChocoboBreeding;
using Saucy.ChocoboRacing;
using Saucy.Framework;
using SirenBox.LeapOfFaith;
using System;
using System.Numerics;
using Gate = Saucy.Framework.Module.GateType;

namespace Saucy;

public partial class PluginUI
{
    private bool _miniActive;
    private Vector2 _miniAnchor;
    private float _miniWidth;
    private bool _miniWidthChosen;
    private ImGuiWindowFlags _normalFlags;
    private Vector2? _normalSize;
    private ImGuiCond _normalCondition;
    private WindowSizeConstraints? _normalLimits;

    private void CaptureRibbonAnchor()
    {
        var size = ImGui.GetWindowSize();
        if (!_miniWidthChosen) _miniWidth = Math.Clamp(size.X / GuideScale, 280, 976);
        _miniAnchor = ImGui.GetWindowPos() + new Vector2(size.X * .5f, 0);
    }

    private void EndRibbonWindow()
    {
        if (!_miniActive) return;
        Flags = _normalFlags;
        Size = _normalSize;
        SizeCondition = _normalCondition;
        SizeConstraints = _normalLimits;
        _miniActive = false;
    }

    private void PrepareRibbonWindow()
    {
        if (!_stars.Minimized)
        {
            EndRibbonWindow();
            return;
        }
        var viewport = ImGui.GetMainViewport();
        float scale = GuideScale;
        var size = StarryView.RibbonSize(_miniWidth, viewport.WorkSize.X / scale);
        if (!_miniActive)
        {
            // A separate ImGui ID keeps position, scroll and resizable dimensions of the
            // full guide intact. Do not write the transient strip geometry to the ini.
            _normalFlags = Flags;
            _normalSize = Size;
            _normalCondition = SizeCondition;
            _normalLimits = SizeConstraints;
            _miniActive = true;
            Flags |= ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize
                | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.NoSavedSettings;
            SizeCondition = ImGuiCond.Always;
            SizeConstraints = null;
            var pos = _miniAnchor - new Vector2(size.X * scale / 2, 0);
            ImGui.SetNextWindowPos(Vector2.Clamp(pos, viewport.WorkPos,
                viewport.WorkPos + Vector2.Max(Vector2.Zero, viewport.WorkSize - size * scale)), ImGuiCond.Always);
        }
        Size = size * (scale / ImGuiHelpers.GlobalScale);
    }

    private void AdjustRibbonWidth(float delta)
    {
        if (delta == 0) return;
        _miniWidth = Math.Clamp((ImGui.GetWindowSize().X + delta) / GuideScale, 280, 976);
        _miniWidthChosen = true;
    }

    private static string RibbonRaceStage() => ChocoboRacingSession.Status switch
    {
        "In queue" or "Queuing" => "排队中",
        "Waiting for the race to start" => "等待起跑",
        "Checking your chocobo's rank" => "确认等级",
        "Racing" => "读取赛程",
        _ => ChocoboRacingSession.Settling ? "结算中" : "准备比赛"
    };

    private static RibbonStatus RibbonFromLeap()
    {
        var live = LeapSession.Pilot;
        var plan = live != null && (live.Phase is LeapPhase.Running or LeapPhase.Chest || live.Completed)
            ? live.Route : null;
        int jumps = plan?.Jumps ?? 0;
        int done = live == null ? 0 : plan?.LandedJumps(live.RemainingLegs) ?? 0;
        bool won = live?.Completed == true;
        return new(NavItem.LeapOfFaith, LeapSession.Message,
            jumps > 0 ? $"{done} / {jumps} 跳" : won ? "已完成" : "",
            won ? 1f : jumps > 0 ? (float)done / jumps : null,
            live?.Course != null ? $"奖牌 {live.Collected.Count}" : "",
            Won: won, Held: live?.Phase == LeapPhase.Idle);
    }

    private static RibbonStatus RibbonFromRescue()
    {
        int jumps = RescueSession.Jumps, done = RescueSession.Landed;
        bool won = RescueSession.Picture == 22;
        var place = RescueSession.Place;
        return new(NavItem.Cliffhanger,
            (place == null ? "" : place + " · ") + RescueSession.Message,
            jumps > 0 ? $"{done} / {jumps} 跳" : "",
            won ? 1f : jumps > 0 ? (float)done / jumps : null,
            RescueSession.Manual ? "手动接管" : "",
            East: RescueSession.East, Waiting: RescueSession.Picture == 7,
            Won: won, Held: RescueSession.Manual);
    }

    private static RibbonStatus Playing(NavItem item, string action = "进行中")
    {
        var progress = RunProgress(item);
        return new(item, action, progress?.Text ?? "", progress?.Done);
    }

    private static RibbonStatus? RibbonFromGate(Gate gate, bool automatic) => gate switch
    {
        Gate.SliceIsRight when automatic || C.IsModuleEnabled(ModuleNames.SliceIsRight)
            => Playing(NavItem.SliceIsRight, automatic ? GoldSaucerGateRunner.Status : "进行中"),
        Gate.AnyWayTheWindBlows when automatic || C.IsModuleEnabled(ModuleNames.AnyWayTheWindBlows)
            => Playing(NavItem.AnyWayTheWindBlows, automatic ? GoldSaucerGateRunner.Status : "进行中"),
        Gate.AirForceOne when automatic || C.IsModuleEnabled(ModuleNames.AirForceOne)
            => Playing(NavItem.AirForceOne, automatic ? GoldSaucerGateRunner.Status : "进行中"),
        Gate.LeapOfFaith when automatic => Playing(NavItem.LeapOfFaith, GoldSaucerGateRunner.Status),
        Gate.Cliffhanger when automatic => Playing(NavItem.Cliffhanger, GoldSaucerGateRunner.Status),
        _ => null
    };

    private static NavItem? RibbonFromFiller(BetweenGatesActivity? game) => game switch
    {
        BetweenGatesActivity.CuffACur => NavItem.CuffACur,
        BetweenGatesActivity.OutOnALimb => NavItem.OutOnALimb,
        BetweenGatesActivity.FinerMiner => NavItem.FinerMiner,
        BetweenGatesActivity.CrystalTowerStriker => NavItem.CrystalTowerStriker,
        BetweenGatesActivity.MonsterToss => NavItem.MonsterToss,
        BetweenGatesActivity.MooglesPaw => NavItem.MooglesPaw,
        BetweenGatesActivity.MiniCactpot => NavItem.MiniCactpot,
        BetweenGatesActivity.JumboCactpot => NavItem.JumboCactpot,
        BetweenGatesActivity.Mahjong => NavItem.Mahjong,
        BetweenGatesActivity.TripleTriad => NavItem.TripleTriad,
        BetweenGatesActivity.ChocoboRacing => NavItem.ChocoboRacing,
        BetweenGatesActivity.ChocoboBreeding => NavItem.ChocoboBreeding,
        _ => null
    };

    private RibbonStatus ReadRibbon(GuideRace race)
    {
        var task = CurrentRibbonTask(race);
        if ((GoldSaucerGateRunner.BreedingWait ?? BreedingRun.ActiveWait) is { } wait)
        {
            var remaining = wait.Step.At - DateTime.Now;
            string timer = remaining <= TimeSpan.Zero ? "可领鸟" : $"领鸟 {Math.Floor(remaining.TotalMinutes):0}:{remaining.Seconds:00}";
            if (task.Item is NavItem.GateRunner or NavItem.ChocoboBreeding && !StableErrand.IsRunning)
                return WithMeter(new(NavItem.ChocoboBreeding, "等待雏鸟成长", timer),
                    RibbonMeter.Countdown(Math.Max(0, remaining.TotalSeconds), 30 * 60, "领鸟", "凭证上的领鸟倒计时"));
            task = task with { Extra = timer };
        }
        var meter = SessionMeter(task.Item);
        if (BoardMeter(task.Item) is { } board)
        {
            if (string.IsNullOrEmpty(task.Extra))
                task = task with { Extra = meter?.Label ?? task.Readout };
            meter = board;
        }
        return WithMeter(task, meter);
    }

    // Observe the top-level session and its active child. A pinned page or an enabled
    // background assist alone is not a running task.
    private RibbonStatus CurrentRibbonTask(GuideRace race)
    {
        RibbonStatus Race() => RibbonStatus.RaceStrip(race, _guideReading?.Place, _guideReading?.Stamina, RibbonRaceStage());
        if (race.InRace || ChocoboRacingSession.IsActive) return Race();
        if (RescueSession.Working) return RibbonFromRescue();
        if (LeapSession.Working || LeapSession.Pilot != null) return RibbonFromLeap();
        if (GoldSaucerGateRunner.IsInTournament || TriadOpenTournament.IsInside)
            return Playing(NavItem.OpenTournament, "公开赛进行中");
        if (RibbonFromGate(GoldSaucerGateRunner.RibbonGate, true) is { } tour) return tour;
        if (GateDirector.InSaucer && GateDirector.IsPlayerOnStage()
            && RibbonFromGate(GateDirector.GetCurrentGate(), false) is { } gate) return gate;
        if (Svc.ClientState.TerritoryType == 1335 && C.IsModuleEnabled(ModuleNames.AirForceOne))
            return Playing(NavItem.AirForceOne);
        if (ArrivalSession.Playing(ModuleNames.KeyboundBrawler)) return Playing(NavItem.KeyboundBrawler, "现场挑战");
        if (ArrivalSession.Playing(ModuleNames.Mahjong)) return Playing(NavItem.Mahjong, "现场对局");
        if (ArrivalSession.Playing(ModuleNames.TripleTriad)) return Playing(NavItem.TripleTriad, "现场对战");
        if (GoldSaucerGameActivity.IsBrawlerSessionActive()) return Playing(NavItem.KeyboundBrawler);
        if (CactpotSessionActivity.IsMiniActive && C.IsModuleEnabled(ModuleNames.MiniCactpot)) return Playing(NavItem.MiniCactpot);
        if (CactpotSessionActivity.IsJumboActive && C.IsModuleEnabled(ModuleNames.JumboCactpot)) return Playing(NavItem.JumboCactpot);
        if (TriadCardTour.IsRunning) return Playing(NavItem.CardTour);
        if (TriadBattlehallCup.IsRunning) return Playing(NavItem.BattlehallCup);
        if (GoldSaucerGateRunner.RibbonCards) return Playing(NavItem.Deck, GoldSaucerGateRunner.Status);
        if (StableErrand.IsRunning || BreedingRun.IsBusy)
        {
            var training = StableErrand.CurrentStep?.Training != null || GoalRun.Current?.Step?.Training != null;
            string msg = Loc.T(StableErrand.IsRunning ? StableErrand.Status : BreedingRun.Status);
            return new(NavItem.ChocoboBreeding, msg, training && GoalRun.Active ? $"已训练 {GoalRun.SessionsDone} 次" : "", Training: training);
        }
        if (ChocoboRacingSession.IsEnabled) return Race();
        if (RibbonFromFiller(GoldSaucerGateRunner.RibbonFiller) is { } filler) return Playing(filler, "巡回空档");
        if (Mahjong.MahjongSession.IsEnabled) return Playing(NavItem.Mahjong);
        if (TriadRunSession.ModuleEnabled) return Playing(NavItem.TripleTriad);
        if (ArcadePlayer.FindEnabled() is { } player)
            return Playing(player.Machine switch
            {
                GoldSaucerArcadeMachine.Cuff => NavItem.CuffACur,
                GoldSaucerArcadeMachine.Striker => NavItem.CrystalTowerStriker,
                GoldSaucerArcadeMachine.Toss => NavItem.MonsterToss,
                GoldSaucerArcadeMachine.Paw => NavItem.MooglesPaw,
                GoldSaucerArcadeMachine.Miner => NavItem.FinerMiner,
                _ => NavItem.OutOnALimb
            });
        if (GoldSaucerArcadeMachineHelper.IsEnabled(GoldSaucerArcadeMachine.Limb)) return Playing(NavItem.OutOnALimb);
        if (GoldSaucerArcadeMachineHelper.IsEnabled(GoldSaucerArcadeMachine.Miner)) return Playing(NavItem.FinerMiner);
        if (LeapSession.Active) return RibbonFromLeap();
        if (RescueSession.Active) return RibbonFromRescue();
        if (GoldSaucerGateRunner.PlaysTournamentsOnly) return Playing(NavItem.OpenTournament, GoldSaucerGateRunner.Status);
        if (GoldSaucerGateRunner.IsRunning) return Playing(NavItem.GateRunner, GoldSaucerGateRunner.Status);
        if (BreedingRun.IsRunning || GoalRun.Active)
            return Playing(NavItem.ChocoboBreeding, BreedingRun.IsRunning ? Loc.T(BreedingRun.Status) : GoalRun.Notice);
        return new(NavItem.Home, "空闲", "");
    }
}
