// SPDX-License-Identifier: AGPL-3.0-or-later
using ECommons.UIHelpers.AddonMasterImplementations;
using FFXIVClientStructs.FFXIV.Client.Game.Event;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Lumina.Text.ReadOnly;
using Saucy.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using static ECommons.GenericHelpers;

namespace Saucy.Quests;

internal sealed unsafe partial class ParkQuest
{
    private Dictionary<string, ReadOnlySeString>? choices;

    private static bool Shown(string addon) => TryGetAddonByName<AtkUnitBase>(addon, out var ui) && ui->IsVisible;
    private static bool DialogOpen() => TalkHelper.IsVisible() || SelectStringHelper.TryGetVisibleSelectString(out _) ||
        SelectStringHelper.TryGetVisibleSelectIconString(out _) || SelectYesnoHelper.IsVisible() ||
        Shown("JournalAccept") || Shown("JournalResult") || Shown("Request") || Shown("PointMenu") || Shown("CutSceneSelectString");

    private bool OwnEvent()
    {
        var framework = EventFramework.Instance();
        if (framework == null) return false;
        var row = QuestRoute.Row(id);
        return framework->EventState1.EventId.Id == row || framework->EventState2.EventId.Id == row;
    }

    private bool OwnWindow(AtkUnitBase* window)
    {
        if (OwnEvent()) return true;
        // Some quests switch to a generic journal scene. The title must still match exactly.
        if (window == null || string.IsNullOrWhiteSpace(name)) return false;
        for (var i = 0; i < window->AtkValuesCount; i++)
        {
            var value = window->AtkValues + i;
            if (value->Type is AtkValueType.String or AtkValueType.ManagedString or AtkValueType.ConstString &&
                value->String.HasValue && value->String.ToString().Trim() == name) return true;
        }
        return false;
    }

    private bool LocalText(string? key, out ReadOnlySeString text)
    {
        text = default;
        if (key == null || dialogueSheet == null) return false;
        if (choices == null)
        {
            choices = new(StringComparer.Ordinal);
            foreach (var entry in Svc.Data.GetExcelSheet<QuestText>(name: dialogueSheet))
                if (!entry.Key.IsEmpty) choices[entry.Key.ToString()] = entry.Value;
        }
        return choices.TryGetValue(key, out text);
    }

    private bool HandleDialogue(QuestStep step, long now)
    {
        if (!DialogOpen()) return false;
        observing = true;
        seenWindowAt = now;
        next = now + 425;
        status = "任务对话";
        if (TryGetAddonByName<AddonJournalAccept>("JournalAccept", out var accept) && accept->IsVisible)
        {
            if (step.Do != "AcceptQuest" || !OwnWindow(&accept->AtkUnitBase))
                Prompt("请核对接取窗口，夜航不会接受其他任务。");
            else if (!clickedJournal && IsAddonReady(&accept->AtkUnitBase) && accept->AcceptButton != null && accept->AcceptButton->IsEnabled)
            {
                clickedJournal = true;
                new AddonMaster.JournalAccept((nint)accept).Accept();
            }
            return true;
        }
        if (TryGetAddonByName<AddonJournalResult>("JournalResult", out var reward) && reward->IsVisible)
        {
            if (step.Do != "CompleteQuest" || !OwnWindow(&reward->AtkUnitBase))
                Prompt("请手动核对交付窗口。");
            else if (choiceReward && (!CoveringUnlock.Contact(id, step) || selectedFeed == 0))
                Prompt("请选择任务奖励并交付，之后自动继续。");
            else if (choiceReward && !clickedJournal && !ChooseFeed(reward, now))
                return true;
            else if (!clickedJournal && IsAddonReady(&reward->AtkUnitBase) && reward->CompleteButton != null && reward->CompleteButton->IsEnabled)
            {
                clickedJournal = true;
                new AddonMaster.JournalResult((nint)reward).Complete();
            }
            return true;
        }

        var stillHere = Svc.Targets.Target?.GameObjectId == actor;
        if (SelectStringHelper.TryGetVisibleSelectIconString(out _))
        {
            if (stillHere && !choseQuest && SelectStringHelper.TrySelectIconStringEntry(name)) choseQuest = true;
            else if (!choseQuest) Prompt("请选择对应的任务名称。");
            return true;
        }
        if (SelectStringHelper.TryGetVisibleSelectString(out var menu))
        {
            if (stillHere && !choseQuest)
            {
                var options = new AddonMaster.SelectString(menu).Entries;
                var i = Array.FindIndex(options, e => e.Text.Trim() == name);
                if (i >= 0 && SelectStringHelper.TrySelectEntry(menu, i))
                {
                    choseQuest = true;
                    return true;
                }
            }
            if (OwnEvent())
            {
                foreach (var option in step.Choices)
                    if (option.Type == "List" && LocalText(option.Answer, out var answer) &&
                        SelectStringHelper.TrySelectEntryByText(menu, answer)) return true;
            }
            Prompt("请手动选择本次对话选项。");
            return true;
        }
        if (SelectYesnoHelper.TryGetVisible(out var yesno))
        {
            if (OwnEvent() && !SelectYesnoHelper.IsBlockedSystemPrompt(yesno))
            {
                var prompt = SelectYesnoHelper.GetPromptText(yesno);
                foreach (var option in step.Choices)
                {
                    if (option.Type != "YesNo" || !LocalText(option.Prompt, out var expected) ||
                        !SelectYesnoHelper.MatchesText(prompt, expected)) continue;
                    if (option.Yes) SelectYesnoHelper.PressYes(yesno);
                    else SelectYesnoHelper.PressNo(yesno);
                    return true;
                }
            }
            Prompt("请手动核对并回答确认框。");
            return true;
        }
        if (TalkHelper.IsVisible() && OwnEvent())
        {
            TalkHelper.TryAdvance("GildedWake.Quest.Dialogue");
            return true;
        }
        Prompt("请手动完成当前交互，任务进度更新后继续。");
        return true;
    }

    private bool ChooseFeed(AddonJournalResult* result, long now)
    {
        var window = &result->AtkUnitBase;
        if (!IsAddonReady(window) || result->CompleteButton == null) return false;
        const int firstOption = 82, canvasNode = 7;
        Span<uint> ids = stackalloc uint[CoveringUnlock.OptionCount];
        if (window->AtkValues != null && window->AtkValuesCount >= firstOption + ids.Length)
        {
            for (int i = 0; i < ids.Length; i++)
            {
                var value = window->AtkValues[firstOption + i];
                ids[i] = value.Type == AtkValueType.UInt ? value.UInt :
                    value.Type == AtkValueType.Int && value.Int > 0 ? (uint)value.Int : 0;
            }
        }
        else ids.Clear();

        int index = CoveringUnlock.Option(selectedFeed, ids);
        var nodes = window->UldManager.NodeList;
        var canvas = nodes != null && window->UldManager.NodeListCount > canvasNode && nodes[canvasNode] != null
            ? nodes[canvasNode]->GetAsAtkComponentJournalCanvas() : null;
        if (index < 0 || canvas == null)
        {
            Prompt("无法确认五种饲料，请手选奖励并交付，随后自动继续。");
            return false;
        }
        if (rewardSelectedAt != 0)
        {
            if (now - rewardSelectedAt > 5000)
            {
                Prompt("请核对饲料并完成交付，随后自动继续。");
                return false;
            }
            return now > rewardSelectedAt && result->CompleteButton->IsEnabled;
        }

        // JournalCanvas click parameters 7..11 select the five optional items.
        // Submit on a later frame, only after the normal completion button unlocks.
        AtkEvent click = default;
        AtkEventData data = default;
        rewardSelectedAt = now;
        status = "领取" + ChocoboBreeding.RaceChocobo.ItemName(selectedFeed);
        Svc.Log.Information($"[夜航] 任务 {id} 选择饲料 {selectedFeed}，奖励位置 {index + 1}");
        canvas->ReceiveEvent(AtkEventType.MouseClick, 7 + index, &click, &data);
        return false;
    }
}
