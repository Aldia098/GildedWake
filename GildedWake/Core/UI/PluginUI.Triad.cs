// SPDX-License-Identifier: AGPL-3.0-or-later
using Saucy.Resources.Triad;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Saucy;

public partial class PluginUI
{
    private void DrawStarryTriad(NavItem item)
    {
        if (item == NavItem.Deck) { DrawCardLibrary(); return; }
        var stats = C.SessionStats;
        var record = stats.GamesPlayedWithSaucy == 0 ? "" : $"本次对战 {stats.GamesPlayedWithSaucy:N0} 局　胜场 {stats.GamesWonWithSaucy:N0}　获得 {stats.CardsDroppedWithSaucy:N0} 张卡牌";
        if (item == NavItem.TripleTriad)
        {
            int mode = C.TriadRunMode == TriadRunMode.None ? 3 : (int)C.TriadRunMode;
            bool fixedCount = mode == 0;
            string? status = TriadRunSession.ModuleEnabled && fixedCount ?
                $"还需 {Math.Max(0, TriadRunSession.NumberOfTimes)} " + (C.TriadWinsOnly ? "胜场" : "局") : null;
            var session = SessionFor(item, "开始对战", record, fixedCount ? Math.Max(1, C.TriadMatchCount) : 0, status);
            _view!.DuelPage(session, new(
                ReadDeckPicker(false, out _, out _), mode,
                new(CardGoals[mode], CardGoals, i => TriadRunSession.ApplyRunMode(
                    i == 3 ? TriadRunMode.None : (TriadRunMode)i, i == 2 ? TriadRunTarget.Resolve() : null)),
                new(Math.Max(1, C.TriadMatchCount), 1, MaxCount, n => TriadRunSession.SyncPlayXTimesSession(n, true)),
                Setting(C.TriadWinsOnly, value => C.TriadWinsOnly = value),
                Setting(C.OnlyUnobtainedCards, value =>
                {
                    C.OnlyUnobtainedCards = value;
                    if (TriadRunTarget.Resolve() is { } npc) TriadCardFarmSession.StartTargets(npc);
                }), mode == 2 && !session.Arrival.On ? ReadOpponent() : null, BalanceOf(C.TriadMgpStop),
                Setting(C.AutoRegisterTriadCards, on => C.AutoRegisterTriadCards = on),
                Setting(C.SellSpareTriadCards, on => C.SellSpareTriadCards = on),
                new("SellNow", TriadSpareCards.IsRunning ? "正在整理卡牌" : "立即整理并出售多余卡牌",
                    TriadSpareCards.IsRunning ? null : TriadSpareCards.StartFromButton),
                Setting(C.CollectionUiEnabled, on => C.CollectionUiEnabled = on),
                Setting(C.OpenAutomatically, on => C.OpenAutomatically = on),
                Setting(C.NotifyCardMatches, on => C.NotifyCardMatches = on),
                Setting(C.LogOutAfterTriadRun, on => C.LogOutAfterTriadRun = on),
                Setting(C.PlaySound, on => C.PlaySound = on), C.PlaySound ? GuideSound() : default, OpenSoundFolder));
            return;
        }

        Session Event(bool running, string label, Action start, Action stop, string? status) =>
            new(item, default, false, new("ManageSlots", "巡回安排", () => _stars.Requested = NavItem.GateRunner, Link: true),
                running ? new("Run", "停止", stop, Stop: true) : new("Run", label, start, true), record, status);

        if (item == NavItem.CardTour)
        {
            var session = Event(TriadCardTour.IsRunning, "开始集卡", TriadCardTour.Start, TriadCardTour.Stop,
                TriadCardTour.IsRunning ? TriadCardTour.Status + "　" + TriadCardTour.Progress : null);
            _view!.CardEvent(session, Limit(C.TriadCardTourMatchLimit, TriadCardTour.MinMatchLimit,
                TriadCardTour.MaxMatchLimit, n => C.TriadCardTourMatchLimit = n), null, null);
        }
        else if (item == NavItem.OpenTournament)
        {
            bool playing = GoldSaucerGateRunner.PlaysTournamentsOnly;
            record = stats.TournamentsPlayed == 0 ? "" : $"本次参加 {stats.TournamentsPlayed} 场　第一名 {stats.TournamentFirstPlaces} 场　获得 {stats.TournamentMGP:N0} 金碟币";
            var session = Event(playing, "参加公开赛", () => GoldSaucerGateRunner.Start(onlyTournaments: true),
                GoldSaucerGateRunner.Stop, playing ? GoldSaucerGateRunner.Status : TriadOpenTournament.SignUpStatus);
            _view!.CardEvent(session, null, null, null);
        }
        else
        {
            bool playing = TriadBattlehallCup.IsRunning;
            bool prize = TriadCupPrize.IsRunning;
            record = stats.CupMatches == 0 ? "" : $"本次大赛 {stats.CupMatches} 局　胜场 {stats.CupWins}　积分 {stats.CupPoints:N0}";
            var session = Event(playing, "报名大赛", TriadBattlehallCup.Start, TriadBattlehallCup.Stop,
                playing ? TriadBattlehallCup.Status + "　" + TriadBattlehallCup.Progress : null);
            if (prize) session = session with { Start = new("Run", "停止领奖", TriadCupPrize.Stop, Stop: true) };
            _view!.CardEvent(session, null, Setting(C.TriadCupPlayNpcs, on => C.TriadCupPlayNpcs = on),
                playing || prize ? null : new("ClaimCup", "领取奖品", TriadCupPrize.Start));
        }
    }

    private static Opponent ReadOpponent()
    {
        TriadRunTarget.RefreshFromPrep();
        var npc = TriadRunTarget.Resolve();
        bool signing = uiReaderPrep.HasMatchRequestUI || TriadUiState.IsMatchRegistrationVisible();
        if (npc == null) return new(signing ? "正在读取对战信息…" : "打开对战申请窗口后显示对手和可获得的卡牌。", [], false);
        TriadCardFarmSession.SyncDisplay(npc);
        string label = TriadNpcDB.Get().FindByID(npc.npcId)?.Name ?? $"NPC {npc.npcId}";
        var cards = TriadCardFarmSession.TempCardsWonList.Select(entry =>
        {
            var info = GameCardDB.Get().FindById((int)entry.Key);
            string? name = info == null ? null : TriadCardDB.Get().FindById(info.CardId)?.Name;
            return (name ?? Loc.Format(TriadStrings.CardX, entry.Key), entry.Value);
        });
        return new(label + (signing ? "　对战申请中" : ""), [.. cards],
            C.OnlyUnobtainedCards && !TriadCardFarmSession.HasUnobtainedNpcRewards(npc));
    }

    private static Pick ReadDeckPicker(bool evaluate, out string[] cards, out string message)
    {
        cards = [];
        var decks = TriadRun.profileGS?.GetPlayerDecks();
        bool loaded = decks?.Any(d => d != null) == true;
        message = loaded ? "卡背仅作示意。选择指定卡组可查看卡名。" : "以上为示例卡背。首次挑战 NPC 后读取实际卡组。";
        var npc = evaluate && loaded ? TriadTargetNpc.FromWorldTarget() : null;
        if (evaluate && loaded && C.UseSimmedDeck && (npc ?? TriadRun.preGameNpc) is { } target)
        {
            var summary = TriadRun.GetAutoPickDeckSummary(target);
            if (!string.IsNullOrWhiteSpace(summary)) message = summary;
        }
        else if (npc != null)
        {
            TriadRun.RefreshPrepRulesFromLive();
            TriadRun.EnsurePreviewEvalForNpc(npc);
            message = "目标对手　" + npc.Name + (TriadRun.IsPreviewEvalPendingForNpc(npc) ? "　正在计算胜率…" : "");
        }

        var names = new List<string> { "自动选牌", "当前卡组", "游戏推荐" };
        var ids = new List<int> { -1, -1, Configuration.GameRecommendedDeckIndex };
        int selected = C.UseSimmedDeck ? 0 : C.SelectedDeckIndex == Configuration.GameRecommendedDeckIndex ? 2 : 1;
        if (decks != null)
            foreach (var deck in decks)
            {
                if (deck == null) continue;
                string name = string.IsNullOrWhiteSpace(deck.name) ? $"卡组 {deck.id + 1}" : deck.name;
                if (npc != null) name = TriadDeckEvalDisplay.FormatDeckNameWithWinChance(name, TriadRun.GetDeckPreviewData(npc, deck.id));
                if (!C.UseSimmedDeck && deck.id == C.SelectedDeckIndex)
                {
                    selected = names.Count;
                    if (evaluate)
                        cards = [.. deck.cardIds.Select(id => id == 0 ? "" : TriadCardDB.Get().FindById(id)?.Name ?? $"卡牌 {id}")];
                }
                names.Add(name);
                ids.Add(deck.id);
            }
        return new(names[selected], [.. names], i =>
        {
            bool wasAuto = C.UseSimmedDeck;
            C.UseSimmedDeck = i == 0;
            if (i != 0) C.SelectedDeckIndex = ids[i];
            if (wasAuto && i != 0) TriadRun.ResetDeckOptimizerState();
            C.Save();
        });
    }

    private static void SelectDeckSource(int from, int to)
    {
        if (from == to) return;
        C.UseCachedOptimizedDeckIfAvailable = to == 1;
        C.AlwaysBuildOptimizedDeck = to == 2;
        if (to == 2 || (from == 1 && to == 0)) TriadRun.ResetDeckOptimizerState();
        else if (!TriadCardFarmSession.IsModeActive()) TriadRun.CancelDeckOptimizerJob(userCancelled: true);
        C.Save();
    }

    private static Construction? ReadConstruction()
    {
        if (!TriadRun.ShouldBuildOptimizedDeck() || !TriadDeckOptimizerJobs.TryGetActive(out var job)) return null;
        return new(job.NpcName, job.FormatBestWinChance() ?? "", job.NumOwnedCards.ToString("N0"),
            job.NumPossibleDecksDesc, job.NumTestedDecksDesc, job.FormatTimeLeftDesc(), Math.Clamp(job.ProgressPercent, 0, 100),
            () => TriadRun.CancelDeckOptimizerJob(userCancelled: true));
    }

    // Reuse a snapshot while the page is open. Directory enumeration and cache parsing
    // must not run on every draw. A switch of characters always invalidates the snapshot.
    private CardCache[]? deckSnapshot;
    private ulong deckOwner;
    private void DrawCardLibrary()
    {
        var owner = Svc.ClientState.IsLoggedIn && Svc.PlayerState.IsLoaded ? Svc.PlayerState.ContentId : 0;
        if (deckSnapshot == null || owner != deckOwner)
        {
            deckOwner = owner;
            deckSnapshot = owner == 0 ? [] : [..TriadOptimizedDeckCacheStore.GetCharacterCacheViews().Select(v=>
                new CardCache(v.ContentId.ToString(),v.DisplayName,v.IsCurrentCharacter,[..v.Entries.Select(FormatCacheLine)]))];
        }
        var picker = ReadDeckPicker(true, out var cards, out var summary);
        int source = C.AlwaysBuildOptimizedDeck ? 2 : C.UseCachedOptimizedDeckIfAvailable ? 1 : 0;
        var workers = Configuration.ClampDeckOptimizerMaxThreads(C.DeckOptimizerMaxThreads);
        string threads = $"优化时使用 {SaucyParallelism.DeckOptimizerThreads} / {Environment.ProcessorCount} 个逻辑核心。";
        if (SaucyParallelism.IsWineHost) threads += "当前环境最多使用一半核心。";
        if (source > 0) threads += "匹配的优化卡组会写入游戏里的第 5 组。";
        _view!.DeckPage(new(picker, cards, summary, C.UseSimmedDeck,
            new(DeckSources[source], DeckSources, i => SelectDeckSource(source, i)),
            Limit(workers, 0, Environment.ProcessorCount, i => C.DeckOptimizerMaxThreads = Configuration.ClampDeckOptimizerMaxThreads(i)),
            Limit(Math.Clamp(C.DeckOptimizerTimeoutMinutes, 1, 15), 1, 15, i => C.DeckOptimizerTimeoutMinutes = i),
            Setting(C.ShowOptimizerChatSpam, on => C.ShowOptimizerChatSpam = on),
            Setting(C.SkipOptimizedDeckForBeatenOrCompletedNpcs, on => C.SkipOptimizedDeckForBeatenOrCompletedNpcs = on),
            Setting(C.PauseOptimizedDeckBuildWhileQuestionable, on => C.PauseOptimizedDeckBuildWhileQuestionable = on),
            threads, ReadConstruction(), deckSnapshot, () =>
            {
                if (owner != 0 && Svc.ClientState.IsLoggedIn && Svc.PlayerState.IsLoaded && owner == Svc.PlayerState.ContentId)
                    TriadOptimizedDeckCacheStore.ClearActiveCharacter();
                deckSnapshot = null;
            }, () => deckSnapshot = null));
    }

    private static string FormatCacheLine(TriadOptimizedDeckCacheEntry entry)
    {
        var npc = string.IsNullOrWhiteSpace(entry.NpcName) ? Loc.Format(TriadStrings.NPCX, entry.NpcId) : entry.NpcName;
        var rules = string.Join("、", (entry.SessionKey ?? "").Split(':', StringSplitOptions.RemoveEmptyEntries).Skip(1));
        string built = entry.BuiltUtcTicks > 0 && entry.BuiltUtcTicks <= DateTime.MaxValue.Ticks
            ? new DateTime(entry.BuiltUtcTicks, DateTimeKind.Utc).ToLocalTime().ToString("g", CultureInfo.CurrentCulture)
            : TriadStrings.UnknownTime;
        return string.Join("　", new[] { npc, rules, entry.EstWinChance > 0 ? $"起手胜率 {entry.EstWinChance:P0}" : "", built }.Where(t => t.Length > 0));
    }
}
