using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using Saucy.Resources.Triad;
namespace Saucy.TripleTriad;

internal static class TriadNpcQuestUi
{
    private static uint _cachedQuestId;
    private static long refreshAt;
    private static QuestSnapshot? _snapshot;

    public static void InvalidateCache()
    {
        _cachedQuestId = 0;
        _snapshot = null;
    }

    public static void DrawUnlockQuestIconRow(GameNpcInfo? npcInfo)
    {
        var questId = npcInfo == null ? 0 : TriadNpcUnlockHelper.GetMissingQuest(npcInfo);
        if (questId == 0)
        {
            return;
        }

        var snapshot = GetSnapshot(questId);
        if (snapshot.IsComplete)
        {
            return;
        }

        var questName = TriadNpcUnlockHelper.GetQuestName(questId);
        if (string.IsNullOrEmpty(questName))
        {
            questName = Loc.Format(TriadStrings.QuestX, questId);
        }

        var tooltip = BuildTooltip(snapshot, questName);

        using var questDisabled = ImRaii.Disabled(!snapshot.HasAutomationPath);
        ImGuiLayout.DrawIconTextRow(
            FontAwesomeIcon.BookOpen,
            tooltip,
            () => HandleUnlockQuestClick(questId),
            () => ImGui.Text(questName));
    }

    private static void HandleUnlockQuestClick(uint questId)
    {
        InvalidateCache();
        ParkQuest.Start(questId);
    }

    private static string? BuildTooltip(QuestSnapshot snapshot, string questName)
    {
        if (!snapshot.HasAutomationPath) return "此任务没有可用的内置路线。";
        return snapshot.CanStart ? $"引导完成《{questName}》，战斗与可选奖励由你操作。" : snapshot.StatusMessage;
    }

    private static QuestSnapshot GetSnapshot(uint questId)
    {
        if (_snapshot != null && _cachedQuestId == questId && System.Environment.TickCount64 < refreshAt)
        {
            return _snapshot;
        }

        _cachedQuestId = questId;
        refreshAt = System.Environment.TickCount64 + 1000;
        _snapshot = BuildSnapshot(questId);
        return _snapshot;
    }

    private static QuestSnapshot BuildSnapshot(uint questId)
    {
        var known = QuestRoute.For(questId) != null;
        if (TriadMemoryReads.IsQuestCompleteOrUnneeded(questId)) return CompleteSnapshot(known);
        var blocked = ParkQuest.Blocked(questId);
        return new()
        {
            IsComplete = false, HasAutomationPath = known, CanStart = blocked == null, StatusMessage = blocked
        };
    }

    private static QuestSnapshot CompleteSnapshot(bool hasAutomationPath) =>
        new()
        {
            IsComplete = true, HasAutomationPath = hasAutomationPath, CanStart = false, StatusMessage = null
        };

    private sealed class QuestSnapshot
    {
        public required bool IsComplete { get; init; }
        public required bool HasAutomationPath { get; init; }
        public required bool CanStart { get; init; }
        public required string? StatusMessage { get; init; }
    }
}
