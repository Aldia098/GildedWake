// SPDX-License-Identifier: AGPL-3.0-or-later
using Saucy.TripleTriad;

internal static class TriadCardTourTests
{
    private static void Check(bool ok, string label)
    {
        if (!ok) throw new InvalidDataException(label);
    }

    public static void Run()
    {
        // Miounne drops cards 12 and 30. The second card can be reported after
        // the results have closed, before either item is registered.
        const int first = 1, next = 2;
        var plan = new TriadCardTourPlan(() => [first, next]);
        var drops = new HashSet<int>();
        bool Missing(int npc) => npc == first ? !drops.Contains(12) || !drops.Contains(30) : !drops.Contains(70);

        Check(plan.Next(Missing) == first, "Card tour skipped first opponent");
        drops.Add(12);
        var leave = TriadCardTourPlan.ShouldMoveOn(5, 4, 4, 50, Missing(first));
        Check(!leave && TriadCardTourPlan.DecideRequest(first, first, false, !leave) == TriadRequestAction.Challenge,
            "Card tour must continue while a reward is missing");

        drops.Add(30);
        leave = TriadCardTourPlan.ShouldMoveOn(6, 5, 0, 50, Missing(first));
        Check(leave && TriadCardTourPlan.DecideRequest(first, first, false, !leave) == TriadRequestAction.Decline,
            "A late final card must decline the matching request without waiting for timeout");
        foreach (var playing in new[] { false, true })
        {
            Check(TriadCardTourPlan.DecideRequest(first, null, false, playing) == TriadRequestAction.Wait &&
                  TriadCardTourPlan.DecideRequest(first, next, false, playing) == TriadRequestAction.Wait &&
                  TriadCardTourPlan.DecideRequest(first, first, true, playing) == TriadRequestAction.Wait &&
                  TriadCardTourPlan.DecideRequest(null, first, false, playing) == TriadRequestAction.Wait,
                "Card tour acted on an unrelated or incomplete request");
        }

        plan.Leave(first, 6, 5);
        Check(plan.Next(Missing) == next, "Card tour did not advance");
        drops.Add(70);
        plan.Leave(next, 1, 1);
        Check(plan.Next(Missing) == null, "Card tour repeated a completed opponent");
        Check(TriadCardTourPlan.ShouldMoveOn(50, 40, 50, 50, true) &&
              TriadCardTourPlan.ShouldMoveOn(10, 2, 7, 50, true) &&
              !TriadCardTourPlan.ShouldMoveOn(10, 3, 7, 50, true), "Card tour visit limits");
        Console.WriteLine("Card tour: late final drop, request ownership, visit limits and next opponent passed.");
    }
}
