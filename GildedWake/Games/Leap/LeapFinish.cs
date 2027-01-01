// SPDX-License-Identifier: AGPL-3.0-or-later
namespace Saucy;

internal enum FinishAction { Wait, Interact, Confirm, Leave, HandOff }

// One instance per approach to the goal. Times are milliseconds since landing.
// Reaching the goal, getting a confirmation and being awarded a score are distinct.
internal sealed class LeapFinish
{
    private const int RetryMs = 1500;
    private const int ResultDelayMs = 3000;
    private const int Limit = 3;
    private int interactions, confirmations, exits;
    private long retryAt;
    private long? resultAt;
    private bool eventStarted, sawQuestion, questionClosed;
    public bool Requested => interactions != 0;
    public bool Scored => resultAt.HasValue;
    public string Message { get; private set; } = "到达终点，正在交互";

    // Use the whole CN question. Never accept a generic yes/no, a signup prompt
    // or a question just because the name of the activity occurs somewhere in it.
    internal static bool IsEndQuestion(string prompt)
    {
        const string target = "要结束虚景跳跳乐大挑战吗?";
        int i = 0;
        foreach (char c in prompt)
        {
            if (char.IsWhiteSpace(c) || c is '\u200b' or '\ufeff' or '“' or '”' or '"' or '「' or '」' or '『' or '』') continue;
            if (i >= target.Length || (c == '？' ? '?' : c) != target[i++]) return false;
        }
        return i == target.Length;
    }

    public void Interacted(long now)
    {
        interactions++;
        retryAt = now + RetryMs;
        Message = "已到终点，等待结束确认";
    }

    public FinishAction Advance(long now, bool automatic, bool busy, string? prompt, bool canConfirm, bool results, bool canExit)
    {
        if (results && Requested) resultAt ??= now;
        if (resultAt is long shown)
        {
            if (!results)
            {
                Message = "已结算，等待离场";
                return now - shown >= 30000 ? HandOff("已结算，请确认是否已离场") : FinishAction.Wait;
            }
            if (!automatic || now - shown >= 15000)
                return HandOff("已结算，请手动退出成绩窗口");

            Message = "挑战完成，正在退出成绩窗口";
            if (prompt != null || !canExit || now - shown < ResultDelayMs || now < retryAt || exits >= Limit)
                return FinishAction.Wait;
            exits++;
            retryAt = now + RetryMs;
            return FinishAction.Leave;
        }

        if (results || !Requested && prompt != null)
            return HandOff("终点已有对话，请手动处理");
        if (now >= (Requested ? 30000 : 12000))
            return HandOff(Requested ? "未收到成绩，请手动确认终点" : "未找到可交互的终点，请手动处理");

        // A busy frame can precede SelectYesno. It only suppresses another
        // interaction. The question still needs a response before scoring.
        if (Requested && (busy || prompt != null)) eventStarted = true;
        if (prompt != null)
        {
            if (string.IsNullOrWhiteSpace(prompt)) return FinishAction.Wait;
            if (!IsEndQuestion(prompt) || questionClosed)
                return HandOff("请手动处理当前对话");
            if (!automatic) return HandOff("已到终点，请手动确认结束");
            if (!sawQuestion)
            {
                sawQuestion = true;
                retryAt = now;
            }
            if (!canConfirm || now < retryAt || confirmations >= Limit) return FinishAction.Wait;
            confirmations++;
            retryAt = now + RetryMs;
            Message = "正在确认结束，等待成绩";
            return FinishAction.Confirm;
        }

        if (sawQuestion) questionClosed = true;
        if (busy || eventStarted || now < retryAt || interactions >= Limit) return FinishAction.Wait;
        return FinishAction.Interact;
    }

    private FinishAction HandOff(string message)
    {
        Message = message;
        return FinishAction.HandOff;
    }
}
