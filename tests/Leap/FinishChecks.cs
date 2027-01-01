using Saucy;
using static Saucy.FinishAction;

internal static class FinishChecks
{
    private const string End = "要结束“虚景跳跳乐大挑战”吗？";

    public static void Run(Action<bool, string> check)
    {
        // No game pointers here. Replay successive frames through the same
        // finish logic as Autopilot.UpdateChest, including the busy frame that
        // previously ended the run before the CN confirmation appeared.
        var finish = new LeapFinish();
        FinishAction Frame(long time, bool busy = false, string? question = null, bool yes = true,
            bool result = false, bool exit = true, bool auto = true) =>
            finish.Advance(time, auto, busy, question, yes, result, exit);
        void Contact()
        {
            finish = new LeapFinish();
            check(Frame(0) == Interact, "approach goal");
            finish.Interacted(0);
        }

        Contact();
        check(Frame(16, busy: true) == Wait && !finish.Scored, "occupied is not completion");
        check(Frame(63, true, "") == Wait, "empty prompt still loading");
        check(Frame(90, true, End, yes: false) == Wait, "yes disabled");
        check(Frame(100, true, End) == Confirm && !finish.Scored, "CN finish question");
        check(Frame(116, true, End) == Wait, "confirm once");
        check(Frame(300) == Wait && !finish.Scored, "no score until result");
        check(Frame(500, result: true) == Wait && finish.Scored, "confirmed score");
        check(Frame(3499, result: true) == Wait, "display results first");
        check(Frame(3500, result: true) == Leave, "leave after three seconds");
        check(Frame(3516, result: true) == Wait && Frame(3600) == Wait, "await zone transfer");
        check(Frame(30500) == HandOff, "no endless wait after result closed");

        foreach (var prompt in new[] { End, "\u200b要结束「虚景跳跳乐大挑战」吗 ?\n", "要结束\"虚景跳跳乐大挑战\"吗？" })
            check(LeapFinish.IsEndQuestion(prompt), "full question and punctuation");
        foreach (var prompt in new[] { "要参加“虚景跳跳乐大挑战”吗？", "要结束“别的挑战”吗？", "放弃奖励？" + End, End + "额外问题", "要结束", "是否退出副本？" })
        {
            Contact();
            check(Frame(120, true, prompt) == HandOff && !finish.Scored, "foreign prompt");
        }

        finish = new LeapFinish();
        check(Frame(0, question: End) == HandOff && !finish.Scored, "do not take over existing prompt");
        finish = new LeapFinish();
        check(Frame(0, result: true) == HandOff && !finish.Scored, "do not take over another result");
        finish = new LeapFinish();
        check(Frame(0, busy: true) == Wait && Frame(12000) == HandOff, "missing goal timeout");
        Contact();
        check(Frame(100, question: End, auto: false) == HandOff && !finish.Scored, "manual confirmation");
        Contact();
        check(Frame(100, result: true, auto: false) == HandOff && finish.Scored, "manual exit");
        Contact();
        check(Frame(100, question: End) == Confirm && Frame(110, result: true, auto: false) == HandOff,
            "toggle off after confirmation");
        Contact();
        check(Frame(100, true) == Wait && Frame(2500) == Wait && Frame(7500, question: End) == Confirm,
            "do not reopen while waiting for server");
        check(Frame(7520) == Wait && Frame(9800, question: End) == HandOff, "do not reopen a closed question");
        Contact();
        check(Frame(100, question: End) == Confirm && Frame(2500) == Wait && Frame(29999) == Wait
            && Frame(30000) == HandOff && !finish.Scored, "missing result timeout");
        Contact();
        check(Frame(500, result: true) == Wait && Frame(3500, result: true, exit: false) == Wait &&
            Frame(3700, question: "其他问题", result: true) == Wait && Frame(3800, result: true) == Leave,
            "direct result, disabled button and unrelated dialog");
        Contact();
        check(Frame(1499) == Wait && Frame(1500) == Interact, "retry interaction");
        finish.Interacted(1500);
        check(Frame(3000) == Interact, "last interaction");
        finish.Interacted(3000);
        check(Frame(4500) == Wait && Frame(30000) == HandOff, "bounded interactions");
        Contact();
        foreach (long time in new[] { 100, 1600, 3100 })
            check(Frame(time, question: End) == Confirm && Frame(time + 1, question: End) == Wait, "throttle confirm");
        check(Frame(4600, question: End) == Wait, "bounded confirmations");
        check(Frame(5500, result: true) == Wait && finish.Scored, "delayed results");
        foreach (long time in new[] { 8500, 10000, 11500 })
            check(Frame(time, result: true) == Leave && Frame(time + 1, result: true) == Wait, "throttle exit");
        check(Frame(13000, result: true) == Wait && Frame(20500, result: true) == HandOff, "bounded exits");
    }
}
