using Dalamud.Bindings.ImGui;
using FFXIVClientStructs.FFXIV.Client.Game;
using Saucy.Arcade;
using Saucy.JumboCactpot;
using Saucy.KeyboundBrawler;
using Saucy.OutOnALimb;
using Saucy.Resources.Core;
using Saucy.Resources.Games;
using System;

namespace Saucy;

public unsafe partial class PluginUI
{
    private const int MaxCount = 99999;

    private Key SlotAction(NavItem item, int goal, bool arrival)
    {
        void Itinerary() => _stars.Requested = NavItem.GateRunner;
        if (arrival || !Enum.TryParse<BetweenGatesActivity>(item.ToString(), out var activity))
            return new("ManageSlots", "巡回安排", Itinerary, Link: true);
        var entries = C.GoldSaucerGates.BetweenGatesGames;
        int count = 0;
        foreach (var entry in entries) if (entry.Game == activity) ++count;
        if (GoldSaucerGateRunner.IsRunning || count > 1)
            return new("ManageSlots", count > 1 ? $"管理巡回 × {count}" : "巡回安排", Itinerary, Link: true);
        return new("Slot", count == 0 ? "加入巡回空档" : "从巡回移除", () =>
        {
            // Never remove a second copy by accident or change a live runner's list.
            if (GoldSaucerGateRunner.IsRunning) { Itinerary(); return; }
            int index = entries.FindIndex(entry => entry.Game == activity);
            if (count == 0 && index < 0) entries.Add(new() { Game = activity, Goal = goal });
            else if (count == 1 && index >= 0) entries.RemoveAt(index);
            C.Save();
        });
    }

    private Session SessionFor(NavItem page, string label, string record, int goal = 0, string? status = null,
        string? instructions = null)
    {
        var site = ArrivalKey(page)!;
        var run = Sessions[page];
        bool armed = ArrivalSession.Armed(site);
        bool playing = ArrivalSession.Playing(site);
        bool listener = ArrivalRules.Listener(site);
        bool running = !listener && !playing && run.IsOn();
        var flag = new Flag(armed, on => ArrivalSession.Set(site, on));
        Key primary;
        if (running)
        {
            primary = new("Run", "停止", () => run.Set(false), Stop: true);
            status ??= RunProgress(page)?.Text;
        }
        else if (armed)
            primary = new("Run", playing ? "停止并接手" : "关闭到场执行", () => ArrivalSession.Set(site, false), Stop: playing);
        else if (listener)
            primary = new("Run", label, () => ArrivalSession.Set(site, true), true, Hint: "只在你进场或打开游戏界面后执行。");
        else primary = new("Run", label, () => run.Set(true), true);
        if (WalletActivity(page) is { } source && source is Stats.Source.Slice or Stats.Source.Wind or
            Stats.Source.Leap or Stats.Source.Rescue or Stats.Source.Mini or Stats.Source.Jumbo)
        {
            var t = C.SessionStats.For(source);
            if (t.Games != 0 || t.Income != 0 || t.Spent != 0)
            {
                string unit = source is Stats.Source.Mini or Stats.Source.Jumbo ? "张" : "局";
                string count = t.Games > 0 ? $"{t.Games:N0} {unit} · " : "";
                string cost = t.Spent > 0 ? $" · 支出 {t.Spent:N0} 金碟币" : "";
                record = $"本次 {count}收入 {t.Income:N0} 金碟币{cost}";
            }
        }
        return new(page, flag, armed && playing, SlotAction(page, goal, armed), primary, record, status, instructions);
    }

    private static Balance BalanceOf(MgpStopSettings stop) => new(
        Setting(stop.Enabled, on => stop.Enabled = on),
        Limit(stop.Target, 1, MgpStopSettings.MaxMgp, n => stop.Target = n));

    private static MachineTune? ReadTuning(GoldSaucerArcadeMachine machine)
    {
        if (machine is not (GoldSaucerArcadeMachine.Limb or GoldSaucerArcadeMachine.Miner)) return null;
        bool limb = machine == GoldSaucerArcadeMachine.Limb;
        var tree = P.LimbManager.Cfg;
        var ore = P.MinerManager.Cfg;
        LimbDifficulty[] levels = [LimbDifficulty.Cactuar, LimbDifficulty.Morbol, LimbDifficulty.Titan];
        var level = Array.IndexOf(levels, limb ? tree.LimbDifficulty : ore.Difficulty);
        var difficulty = Options(level, ["仙人刺", "魔界花", "泰坦"], i =>
        {
            if (limb) tree.LimbDifficulty = levels[i];
            else ore.Difficulty = levels[i];
        });
        return new(difficulty,
            limb ? new(P.LimbManager.Bank, on => P.LimbManager.Bank = on) : new(P.MinerManager.Bank, on => P.MinerManager.Bank = on),
            limb ? Limit(tree.Step, 1, 100, n => tree.Step = n) : Limit(ore.Step, 1, 100, n => ore.Step = n),
            limb ? Limit(tree.MinSecondsForAnotherRound, 0, 120, n => tree.MinSecondsForAnotherRound = n)
                : Limit(ore.MaxRoundsPerGame, 1, 99, n => ore.MaxRoundsPerGame = n),
            () =>
            {
                if (limb) tree.Step = new LimbConfig().Step;
                else ore.Step = new FinerMiner.MinerConfig().Step;
                C.Save();
            });
    }

    private void DrawStarryArcade(NavItem page, GoldSaucerArcadeMachine machine)
    {
        var settings = GoldSaucerArcadeRunSession.GetSettings(machine);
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
        void CountChanged()
        {
            if (GoldSaucerArcadeMachineHelper.IsEnabled(machine)) GoldSaucerArcadeRunSession.SyncSessionCount(machine);
        }
        var session = SessionFor(page, "开始游戏", record, settings.PlayXTimes ? Math.Max(1, settings.MatchCount) : 0);
        _view!.MachinePage(session, new(
            Setting(settings.PlayXTimes, on => { settings.PlayXTimes = on; CountChanged(); }),
            Limit(settings.MatchCount, 1, MaxCount, n => { settings.MatchCount = n; CountChanged(); }),
            BalanceOf(settings.MgpStop),
            Setting(settings.EnableFakeBreak, on =>
            {
                settings.EnableFakeBreak = on;
                if (on) GoldSaucerArcadeFakeBreak.ResetPlayWindow(machine);
                else GoldSaucerArcadeFakeBreak.Clear(machine);
            }),
            Limit(settings.FakeBreakPlayMinutes, 1, 1440, n => settings.FakeBreakPlayMinutes = n),
            Limit(settings.FakeBreakMinutes, 1, 120, n => settings.FakeBreakMinutes = n),
            Setting(settings.RetainerBellTrips, on => settings.RetainerBellTrips = on),
            settings.EnableFakeBreak && GoldSaucerArcadeFakeBreak.TryGetStatusLine(machine, out var msg) ? msg : null,
            ReadTuning(machine), Setting(C.LogOutAfterArcadeRun, on => C.LogOutAfterArcadeRun = on)));
        if (C.ShowDebugUi && ImGui.CollapsingHeader($"{CoreStrings.Debug}###CabinetDebug{machine}"))
        {
            _view.DebugSection("CabinetDebug", 285, () =>
            {
                if (machine == GoldSaucerArcadeMachine.Limb) P.LimbManager.DrawDebug();
                else if (machine == GoldSaucerArcadeMachine.Miner) P.MinerManager.DrawDebug();
                else ArcadePlayer.Find(machine)?.DrawDebug();
            });
        }
    }

    private void DrawGuideActivity(NavItem page)
    {
        var gates = C.GoldSaucerGates;
        Flag? move = page switch
        {
            NavItem.SliceIsRight => Setting(gates.SliceIsRightAutoMovement, on => gates.SliceIsRightAutoMovement = on,
                "识别竹筒与冲撞范围，向附近的安全位置移动。按方向键接管本场。"),
            NavItem.AnyWayTheWindBlows => Setting(gates.WindBlowsAutoMovement, on => gates.WindBlowsAutoMovement = on,
                GamesStrings.PathfindsYouOntoTheSafeSpotWhileYouAreOffIt),
            _ => null
        };
        string? hint = page switch
        {
            NavItem.SliceIsRight => move!.Value.On ? "自行报名，进场后自动避开落下的刀刃。" : "自行报名，进场后只提示落刀范围。",
            NavItem.AnyWayTheWindBlows => move!.Value.On ? "自行报名，进场后自动移到安全点。" : "自行报名，进场后只标出安全点。",
            _ => null
        };
        _view!.ActivityPage(SessionFor(page, "进场后执行", "", instructions: hint), move);
    }

    private void DrawTyping(NavItem page)
    {
        var log = C.SessionStats;
        var record = log.BrawlerGamesPlayed == 0 ? "" :
            $"本次已玩 {log.BrawlerGamesPlayed:N0} 局    获得 {log.BrawlerMGP:N0} 金碟币、{log.BrawlerMGC:N0} 魔光币";
        var im = InventoryManager.Instance();
        var balance = im == null ? null :
            $"当前魔光币 {im->GetInventoryItemCount(KeyboundBrawlerAutomation.MgcItemId, false, false, false):N0} / {KeyboundBrawlerAutomation.MgcCap:N0}";
        var queue = KeyboundBrawlerAutomation.KeyboundBrawlerAutoQueue;
        string? status = Sessions[page].IsOn() && queue ? Loc.T(KeyboundBrawlerAutomation.BrawlerStatus) +
            (C.KeyboundBrawlerPlayXTimes ? $" · 还剩 {KeyboundBrawlerAutomation.RemainingMatches} 局" : "") : null;
        _view!.TypingPage(SessionFor(page, "开始挑战", record, status: status), new(
            new(queue, on => KeyboundBrawlerAutomation.KeyboundBrawlerAutoQueue = on),
            Setting(C.KeyboundBrawlerPlayXTimes, on => C.KeyboundBrawlerPlayXTimes = on),
            Limit(C.KeyboundBrawlerMatchCount, 1, MaxCount, n => C.KeyboundBrawlerMatchCount = n),
            Setting(C.KeyboundBrawlerOpenAutomatically, on => C.KeyboundBrawlerOpenAutomatically = on),
            Limit(C.KeyboundBrawlerMinMsPerCharacter, 100, 2000, n =>
            {
                C.KeyboundBrawlerMinMsPerCharacter = n;
                C.KeyboundBrawlerMaxMsPerCharacter = Math.Clamp(C.KeyboundBrawlerMaxMsPerCharacter, n, 2000);
            }),
            Limit(C.KeyboundBrawlerMaxMsPerCharacter, C.KeyboundBrawlerMinMsPerCharacter, 2000, n => C.KeyboundBrawlerMaxMsPerCharacter = n),
            Limit(C.KeyboundBrawlerRequeueDelaySeconds, 0, MaxCount, n => C.KeyboundBrawlerRequeueDelaySeconds = n),
            Setting(C.KeyboundBrawlerStopAtMgcCap, on => C.KeyboundBrawlerStopAtMgcCap = on),
            balance, KeyboundBrawlerAutomation.ScanFailed ? GamesStrings.ThisGameVersionIsNotSupportedByTheCurrentActionSignature : null));
    }

    private void DrawTickets(NavItem page)
    {
        var gates = C.GoldSaucerGates;
        var player = Svc.PlayerState.ContentId;
        if (page == NavItem.MiniCactpot)
        {
            int seen = MiniCactpot.MiniCactpot.Completed;
            var record = seen == 0 ? "" : $"本次已刮 {seen} 张";
            bool done = gates.MiniCactpotDoneUntilUtc.TryGetValue(player, out var until) && DateTime.UtcNow < until;
            var status = seen > 0 && !C.ScratchAllTickets && ArrivalSession.Armed(ModuleNames.MiniCactpot)
                ? "本次已刮一张。再次开启后可继续。" : null;
            _view!.ScratchPage(SessionFor(page, "打开后刮奖", record, status: status),
                Setting(C.ScratchAllTickets, on => C.ScratchAllTickets = on),
                done ? "巡回已结束" : "以柜台为准");
            return;
        }

        var cfg = C.JumboCactpot;
        bool specific = cfg.NumberMode == JumboCactpotNumberMode.Specific;
        string[] digits = new string[cfg.Limit];
        for (int i = 0; i < digits.Length; ++i)
            digits[i] = specific ? cfg.GetTicketNumber(i) ?? "" : cfg.TryNumber(i, out int number) ? number.ToString("D4") : "0000";
        void SetTicket(int i, string text)
        {
            if (i == 0) cfg.Ticket1Number = text;
            else if (i == 1) cfg.Ticket2Number = text;
            else cfg.Ticket3Number = text;
        }
        void Roll()
        {
            cfg.Roll();
            if (!specific) return;
            for (int i = 0; i < cfg.Limit; ++i) SetTicket(i, Random.Shared.Next(10000).ToString("D4"));
            C.Save();
        }
        int submitted = JumboCactpot.JumboCactpot.Submitted;
        var run = SessionFor(page, "柜台购券", submitted == 0 ? "" : $"本次已提交 {submitted} 张，购券结果以柜台为准。");
        bool valid = cfg.Valid();
        if (!valid && !run.Arrival.On)
            run = run with { Start = run.Start with { Press = null }, Arrival = run.Arrival with { Set = null } };
        _view!.LotteryPage(run, new(Options(specific ? 1 : 0, ["随机选号", "指定四位号码"],
            i => cfg.NumberMode = (JumboCactpotNumberMode)i), specific,
            Limit(cfg.Limit, 1, 3, n => cfg.TicketCount = n), digits,
            (i, text) => { SetTicket(i, text); C.Save(); }, Roll, valid,
            gates.JumboCactpotDoneUntilUtc.TryGetValue(player, out var week) && DateTime.UtcNow < week ?
                "本周巡回已结束。" : null));
    }

    private struct BannerInfo
    {
        public int Mgp;
        public int SessionDelta;
        public string ModuleStatus;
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
        else if (C.IsModuleEnabled(ModuleNames.SliceIsRight) && (ArrivalSession.Playing(ModuleNames.SliceIsRight)))
        {
            status = ModuleDisplayNames.SliceIsRight;
        }
        else if (C.IsModuleEnabled(ModuleNames.AnyWayTheWindBlows) && (ArrivalSession.Playing(ModuleNames.AnyWayTheWindBlows)))
        {
            status = ModuleDisplayNames.AnyWayTheWindBlows;
        }
        else if (C.IsModuleEnabled(ModuleNames.AirForceOne) && (ArrivalSession.Playing(ModuleNames.AirForceOne)))
        {
            status = ModuleDisplayNames.AirForceOne;
        }
        else if (C.IsModuleEnabled(ModuleNames.MiniCactpot) && (ArrivalSession.Playing(ModuleNames.MiniCactpot)))
        {
            status = ModuleDisplayNames.MiniCactpot;
        }
        else if (C.IsModuleEnabled(ModuleNames.JumboCactpot) && (ArrivalSession.Playing(ModuleNames.JumboCactpot)))
        {
            status = ModuleDisplayNames.JumboCactpot;
        }
        else
        {
            status = ModuleDisplayNames.Idle;
        }

        var sessionDelta = (int)Math.Clamp(C.SessionStats.Income - C.SessionStats.SpentMgp, int.MinValue, int.MaxValue);

        return new()
        {
            Mgp = mgp, SessionDelta = sessionDelta, ModuleStatus = status
        };
    }
}
