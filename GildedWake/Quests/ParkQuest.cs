// SPDX-License-Identifier: AGPL-3.0-or-later
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.Types;
using ECommons.GameHelpers;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Control;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using Lumina.Excel.Sheets;
using Saucy.Framework;
using Saucy.IPC;
using System;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;

namespace Saucy.Quests;

// One explicit objective at a time. Never follow NextQuestId or pick up an unrelated quest.
internal sealed unsafe partial class ParkQuest
{
    private static ParkQuest? active;
    internal static bool IsRunning => active != null;
    internal static string Status => active == null ? "待命" : $"{active.name} · {active.status}";

    private readonly ulong owner;
    private readonly ushort id;
    private readonly string name;
    private readonly QuestRoute route;
    private readonly QuestStep issuer;
    private readonly uint targetEnd;
    private readonly bool choiceReward;
    private readonly uint selectedFeed;
    private long rewardSelectedAt;
    private int approachAttempts;
    private readonly string? dialogueSheet;
    private int sequence = -1, index;
    private long changedAt, next, interactedAt, seenWindowAt, routeStartedAt;
    private Task? walk;
    private bool reached, observing, clickedJournal, choseQuest;
    private ulong actor;
    private string status = "准备";
    private string? handOff;

    private ParkQuest(Quest quest, QuestRoute route)
    {
        this.route = route;
        owner = Svc.PlayerState.ContentId;
        id = (ushort)(quest.RowId & 0xFFFF);
        name = quest.Name.ToString();
        var loc = quest.IssuerLocation.Value;
        issuer = new() { Do = "AcceptQuest", Zone = loc.Territory.RowId, At = [loc.X, loc.Y, loc.Z], Object = quest.IssuerStart.RowId };
        targetEnd = quest.TargetEnd.RowId;
        choiceReward = quest.OptionalItemReward.Any(r => r.RowId != 0);
        selectedFeed = CoveringUnlock.Reward(id,
            C.ChocoboRacing.TrainRecommendedStats ? [] : C.ChocoboRacing.TrainedStats,
            quest.OptionalItemReward.Select(r => r.RowId));
        dialogueSheet = QuestText.SheetName(quest.Id.ToString());
    }

    internal static bool Completed(uint quest) => quest != 0 && QuestManager.IsQuestComplete(QuestRoute.Row(quest));
    internal static bool Accepted(uint quest) => quest != 0 && QuestManager.Instance() is var manager &&
        manager != null && manager->IsQuestAccepted((ushort)quest);

    private static bool MatchesRule(uint[] ids, byte join) => ids.Length != 0 && (join == 2 ? ids.Any(Completed) : ids.All(Completed));

    internal static string? Blocked(uint quest)
    {
        if (active != null) return "已有任务在进行，可用 /gwake stop 停止。";
        if (!Svc.ClientState.IsLoggedIn || !Svc.PlayerState.IsLoaded || Svc.Objects.LocalPlayer == null ||
            QuestManager.Instance() == null || Svc.PlayerState.ContentId == 0) return "正在读取角色信息。";
        if (QuestRoute.For(quest) == null || !Svc.Data.GetExcelSheet<Quest>().TryGetRow(QuestRoute.Row(quest), out var row))
            return "没有找到对应的国服任务路线。";
        if (Completed(quest)) return "任务已完成。";
        if (!MappingTheRealm.Available) return "内置寻路暂不可用。";
        if (MappingTheRealm.IsPathing() || AutoRetainerPause.IsBlocking || GoldSaucerGateRunner.IsRunning ||
            LeapSession.Active || RescueSession.Active || TriadRunSession.ModuleEnabled || TriadCardTour.IsRunning ||
            TriadBattlehallCup.IsRunning || GoldSaucerArcadeMachineHelper.AnyEnabled() ||
            ChocoboRacing.ChocoboRacingSession.IsEnabled || GoldSaucerGameActivity.IsAnyGamePlaying())
            return "请先结束当前移动或游玩任务。";
        if (Accepted(quest)) return null;
        var previous = row.PreviousQuest.Select(q => q.RowId).Where(i => i != 0).ToArray();
        if (previous.Length > 0 && !MatchesRule(previous, row.PreviousQuestJoin))
            return "请先完成前置任务。";
        var exclusions = row.QuestLock.Select(q => q.RowId).Where(i => i != 0).ToArray();
        if (MatchesRule(exclusions, row.QuestLockJoin)) return "已完成互斥任务，当前角色无法接取。";
        if (Svc.Objects.LocalPlayer.Level < row.ClassJobLevel[0]) return $"当前职业未达到 {row.ClassJobLevel[0]} 级。";
        return null;
    }

    internal static bool Start(uint questId)
    {
        try
        {
            if (Blocked(questId) is { } reason)
            {
                Svc.Chat.PrintError($"金碟夜航　{reason}");
                return false;
            }
            if (!Player.Interactable || DialogOpen() || Svc.Condition[ConditionFlag.InCombat])
            {
                Svc.Chat.PrintError("金碟夜航　请先退出当前对话或战斗。");
                return false;
            }
            var row = Svc.Data.GetExcelSheet<Quest>().GetRow(QuestRoute.Row(questId));
            active = new(row, QuestRoute.For(questId)!);
            Svc.Chat.Print($"金碟夜航　开始引导《{active.name}》。按 /gwake stop 可随时停止。");
            return true;
        }
        catch (Exception ex)
        {
            Stop();
            Svc.Log.Error(ex, "[夜航] 打开任务失败。");
            Svc.Chat.PrintError("金碟夜航　任务读取失败，请查看 /xllog。");
            return false;
        }
    }

    internal static void Stop()
    {
        var previous = active;
        active = null;
        previous?.CancelWalk();
        TriadNpcQuestUi.InvalidateCache();
    }

    private void CancelWalk()
    {
        if (walk is { IsCompleted: false }) MappingTheRealm.Stop();
        walk = null;
    }

    private void Fail(string reason)
    {
        Svc.Chat.PrintError($"金碟夜航　《{name}》已停止。{reason}");
        Stop();
    }

    private void Prompt(string message)
    {
        status = message;
        if (handOff == message) return;
        handOff = message;
        Svc.Chat.Print($"金碟夜航　《{name}》{message}");
    }

    internal static void Tick()
    {
        if (active == null) return;
        try { active.Update(Environment.TickCount64); }
        catch (Exception ex)
        {
            Svc.Log.Error(ex, $"[夜航] 任务引导异常，{Status}");
            active?.Fail("请手动接管。");
        }
    }

    private void MoveToStep(int seq, int pos, long now)
    {
        CancelWalk();
        sequence = seq;
        index = pos;
        changedAt = now;
        reached = observing = clickedJournal = choseQuest = false;
        approachAttempts = 0;
        rewardSelectedAt = 0;
        actor = 0;
        interactedAt = seenWindowAt = 0;
        handOff = null;
        status = "读取任务进度";
        Svc.Log.Information($"[夜航] 任务 {id} 进度 {sequence}，步骤 {index + 1}");
    }

    private void Update(long now)
    {
        if (!Svc.ClientState.IsLoggedIn || Svc.PlayerState.ContentId != owner) { Stop(); return; }
        if (now < next) return;
        next = now + 175;
        if (Svc.Condition[ConditionFlag.BetweenAreas] || Svc.Condition[ConditionFlag.BetweenAreas51] ||
            Svc.Objects.LocalPlayer == null || !Svc.PlayerState.IsLoaded || QuestManager.Instance() == null) return;
        if (Completed(id))
        {
            if (id == CoveringUnlock.Id && actor != 0 && TalkHelper.IsVisible() && OwnEvent())
            {
                TalkHelper.TryAdvance("GildedWake.Quest.Dialogue");
                return;
            }
            Svc.Chat.Print($"金碟夜航　已完成《{name}》。");
            Stop();
            return;
        }
        if (Svc.Condition[ConditionFlag.InCombat] || Svc.Condition[ConditionFlag.WatchingCutscene] ||
            Svc.Condition[ConditionFlag.OccupiedInCutSceneEvent])
        {
            CancelWalk();
            status = "等待战斗或剧情结束";
            return;
        }
        var manager = QuestManager.Instance();
        var work = manager->GetQuestById(id);
        var seq = work == null ? 0 : work->Sequence;
        if (sequence > 0 && seq == 0)
        {
            if (manager->IsQuestAccepted(id)) return;
            Fail("无法继续确认任务状态。");
            return;
        }

        // A server-side update may arrive a few frames before the final talk bubble closes.
        if (sequence != seq)
        {
            if (actor != 0 && TalkHelper.IsVisible() && OwnEvent())
            {
                TalkHelper.TryAdvance("GildedWake.Quest.Dialogue");
                return;
            }
            MoveToStep(seq, 0, now);
            return;
        }
        if (!route.Steps.TryGetValue(seq, out var steps) || index >= steps.Length)
        {
            Prompt("请按任务提示推进到下一阶段，进度更新后会继续。");
            return;
        }
        var step = steps[index];
        if (step.IsIssuer)
        {
            if (step.Do == "CompleteQuest" && targetEnd != issuer.Object)
            {
                Prompt("交付地点已变化，请按任务日志交付。");
                return;
            }
            step = issuer with { Do = step.Do };
        }
        if (now - changedAt < step.Wait * 1000) return;
        var zone = (uint)Svc.ClientState.TerritoryType;
        var job = work != null ? work->AcceptClassJob : (byte)0;
        if (actor != 0 && HandleDialogue(step, now)) return;
        if (step.Skip(zone, job, Completed, HasItem) || work != null && step.Done(work->Variables) ||
            step.SideQuest != 0 && (Accepted(step.SideQuest) || Completed(step.SideQuest)))
        {
            MoveToStep(seq, index + 1, now);
            return;
        }
        if (actor != 0)
        {
            if (DialogOpen() || !Player.Interactable) return;
            if (observing && now - seenWindowAt >= 850 && index + 1 < steps.Length && step.Bits.Length == 0 && step.Destination == 0)
                MoveToStep(seq, index + 1, now);
            else if (now - Math.Max(interactedAt, seenWindowAt) > 18000)
                Fail("未收到这一步的完成信号，请核对任务日志后重试。");
            return;
        }
        if (DialogOpen() || !Player.Interactable) return;
        if (step.IsManual || step.Point == null)
        {
            CancelWalk();
            Prompt(step.SideQuest != 0 ? "请按任务日志完成关联任务，随后自动继续。" : step.Do switch
            {
                "Duty" or "SinglePlayerDuty" => "请手动完成指定副本，任务进度更新后继续。",
                "Combat" => "请按日志完成战斗，任务进度更新后继续。",
                "Gather" or "Craft" or "Fish" => "请完成采集、制作或捕鱼要求，随后自动继续。",
                _ => "请按任务日志推进到下一阶段。"
            });
            return;
        }

        if (zone != step.Zone && (step.Zone is 915 or 975 || Svc.Condition[ConditionFlag.BoundByDuty56]))
        {
            Prompt("请先进入任务所在区域，切换区域后会继续。");
            return;
        }
        HandleMovement(step, zone, now, steps.Length);
    }

    private static bool HasItem(uint item)
    {
        var inventory = InventoryManager.Instance();
        return inventory != null && inventory->GetInventoryItemCount(item) > 0;
    }

    private void HandleMovement(QuestStep step, uint zone, long now, int count)
    {
        var point = step.Point!.Value;
        if (walk != null)
        {
            if (MappingTheRealm.IsWaitingForMap()) routeStartedAt = now;
            if (!walk.IsCompleted)
            {
                if (now - routeStartedAt > 300000) Fail("移动超时。");
                return;
            }
            if (!walk.IsCompletedSuccessfully)
            {
                if (walk.Exception != null) Svc.Log.Warning(walk.Exception, "[夜航] 任务路线未完成。");
                if (walk.IsCanceled) Stop();
                else Fail("无法到达指定地点。");
                return;
            }
            walk = null;
            reached = true;
            changedAt = now;
        }

        var player = Svc.Objects.LocalPlayer!;
        IGameObject? npc = null;
        if (zone == step.Zone && step.Object != 0)
            npc = Svc.Objects.Where(obj => obj.IsValid() && obj.IsTargetable && step.Matches(zone, obj.BaseId, obj.Position))
                .MinBy(obj => Vector3.DistanceSquared(obj.Position, point));

        bool contact = CoveringUnlock.Contact(id, step);
        var near = zone == step.Zone && (npc == null ? Vector3.Distance(player.Position, point) <= 2.4f :
            contact ? ObjectHelper.IsInInteractRange(npc) :
                ObjectHelper.GetHorizontalEdgeDistance(npc) <= 2.6f && MathF.Abs(npc.Position.Y - player.Position.Y) < 3f);
        if (contact && npc != null && CoveringUnlock.Approach(near, approachAttempts) is { } radius)
        {
            if (MappingTheRealm.IsPathing() || reached && now - changedAt < 600) return;
            status = $"正在靠近{npc.Name}";
            routeStartedAt = now;
            approachAttempts++;
            walk = MappingTheRealm.PathToArea(zone, npc.Position, radius, Stop);
            return;
        }
        if (!near && !reached)
        {
            if (MappingTheRealm.IsPathing()) return;
            status = "正在前往任务地点";
            routeStartedAt = now;
            walk = step.Object == 0 || step.Do is "WalkTo" or "WaitForNpcAtPosition"
                ? MappingTheRealm.PathToArea(step.Zone, point, 1.2f, Stop)
                : MappingTheRealm.PathToInteractable(step.Zone, point, step.Object, Stop);
            return;
        }
        if (step.Do == "WalkTo" && near)
        {
            if (step.Destination == 0 && index + 1 < count) MoveToStep(sequence, index + 1, now);
            else if (now - changedAt > 22000) Prompt("请走到任务标记处，进度更新后继续。");
            return;
        }
        if (step.Do == "WaitForNpcAtPosition")
        {
            if (npc != null && Vector3.Distance(npc.Position, point) < 2.5f) MoveToStep(sequence, index + 1, now);
            else if (now - changedAt > 45000) Fail("没有等到任务目标。");
            return;
        }
        if (!near || npc == null && !(step.Ground && step.Do == "UseItem"))
        {
            if (now - changedAt > 15000)
            {
                Svc.Log.Warning($"[夜航] 任务 {id} 进度 {sequence}，区域 {zone}/{step.Zone}，目标 {step.Object}，可见 {npc != null}，距离 {Vector3.Distance(player.Position, npc?.Position ?? point):F2}，靠近 {approachAttempts} 次。");
                Fail(npc == null ? "没有找到匹配的任务目标，已保留进度。" : "未能靠近任务目标，已保留进度。");
            }
            return;
        }

        status = "等待任务交互";
        if (step.Do == "Emote" && npc != null)
        {
            var emote = step.Emote switch { "kneel" => 19u, "rally" => 34u, "disappointed" => 49u, "pet" => 105u, _ => 0u };
            if (emote == 0) { Prompt("请对目标做出任务要求的表情。"); return; }
            Svc.Targets.Target = npc;
            EmoteManager.Instance()->ExecuteEmote((ushort)emote);
        }
        else if (step.Do == "UseItem")
        {
            if (step.Item is < 2000000 or > 2999999 || !HasItem(step.Item))
            {
                Prompt("请按任务日志使用指定任务道具。");
                return;
            }
            if (step.Ground)
            {
                var destination = point;
                ActionManager.Instance()->UseActionLocation(ActionType.EventItem, step.Item, location: &destination);
            }
            else
            {
                Svc.Targets.Target = npc!;
                AgentInventoryContext.Instance()->UseItem(step.Item);
            }
        }
        else if (step.Do is "Interact" or "AcceptQuest" or "CompleteQuest")
        {
            if (!ObjectHelper.TryInteractWithObject(npc!, "GildedWake.Quest.Interact")) return;
        }
        else
        {
            Prompt("请手动完成这一阶段。");
            return;
        }
        actor = npc?.GameObjectId ?? ulong.MaxValue;
        interactedAt = now;
        next = now + 450;
    }
}
