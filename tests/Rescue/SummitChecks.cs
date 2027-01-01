using System.Numerics;
using Saucy;
using SirenBox.LeapOfFaith;
using SirenBox.LeapOfFaith.Nav;

internal static class SummitChecks
{
    internal static void Run(RescueSite site, Route route, Action<bool, string> check)
    {
        var chick = site.Summit;
        var landing = route.Legs.OfType<Leg.Jump>().Last().Leap.Landing;
        var approach = Vector3.Normalize(landing - chick);
        Vector3 At(float distance) => chick + distance * approach;

        // In the original failure the client reported an interactable object
        // as soon as we crossed the 3.2-yalm summit boundary.
        check(site.OnSummit(At(3.19f)) && !site.AtFinalWalk(At(3.19f), chick), "walk past outer range");
        check(!site.AtFinalWalk(At(2), null) && site.AtFinalWalk(At(1), null), "missing NPC never shortens the route");
        check(site.AtFinalWalk(At(1.4f), At(.5f)), "live chick can be offset from marker");

        using var climb = new RescueClimb(site);
        var feet = At(1.05f);
        bool Ready(long ms, bool retry = false, bool range = true) =>
            climb.ReadyForChick(feet, chick, range, retry, ms);
        check(!Ready(10) && !Ready(509), "do not interact on the frame we stop");
        // Sub-threshold steps add up. Waiting only one frame after turning
        // or drifting along the platform can race the server's position.
        feet = At(1.02f);
        check(!Ready(509), "small drift");
        feet = At(.98f);
        check(!Ready(510) && !Ready(1009) && Ready(1010), "stationary for half a second");
        check(!Ready(4210, retry: true) && Movement.Current?.Direction != null, "close in after rejection");
        var drive = Movement.Current!;
        var back = new Vector2(approach.X, approach.Z);
        check(Vector2.Dot(back, drive.Direction!.Value) < -.98f && drive.JumpRequests == 0,
            "correction walks toward the chick without jumping");
        check(!climb.ReadyForChick(feet, null, true, true, 4220) && drive.Direction == null,
            "immediately let go if chick disappears");
        check(!Ready(4230, true) && drive.Direction != null, "resume after chick returns");
        feet = At(.61f);
        check(!Ready(4320, true) && drive.Direction == null && !Ready(4819, true) &&
            !Ready(4820, true, false) && Ready(4830, true), "settled retry still needs client range");
        climb.Release();
        check(!Ready(5000) && !climb.ReadyForChick(feet, chick + Vector3.UnitY, true, false, 5600)
              && !Ready(5700), "height and pause invalidate previous standstill");

        feet = At(1);
        RescueWorld.Bombs.Add(new(412, At(-1.65f), RescueBomb.NameId, 44, 44, false));
        check(!Ready(6000, true) && drive.Direction == null, "do not correct into an explosion");
        RescueWorld.Bombs.Clear();
        check(!Ready(7500, true) && drive.Direction != null, "release after danger");
        check(!Ready(8800, true) && drive.Direction == null, "no indefinite steering against a wall");
        climb.Release();
        drive.UserInput = true;
        check(!Ready(8900, true) && drive.Direction == null && drive.JumpRequests == 0,
            "respect manual input at the top");
    }

    internal static void Dialogue(Action<bool, string> check)
    {
        var live = new RescueEvent(RescueSite.Colossus, 1500, true, false);
        RescueStep Tick(RescueFlow flow, bool busy = false, bool finished = false) =>
            flow.Decide(4, 144, 1000, live with { Finished = finished }, false, false, false, true, false, busy);
        var first = new RescueFlow(4, true, 1470);
        check(Tick(first) == RescueStep.Climb && first.CanAskChick, "entered");
        first.AskedChick();
        check(Tick(first, busy: true) == RescueStep.Climb && Tick(first) == RescueStep.Climb &&
            first.CanAskChick && !first.Confirmed, "a busy frame alone is no reply");
        first.AskedChick();
        check(!first.CanAskChick && !first.Confirmed, "limit to one correction and one retry");
        first.TakeOver(true);
        check(first.Manual && first.ChickRequests == 0 && Tick(first) == RescueStep.Manual,
            "hand over after a refused interaction");
        check(first.Resume(4, 1000, live) && first.CanAskChick, "manually resume on summit");
        first.AskedChick();
        first.SawChickDialogue();
        check(Tick(first) == RescueStep.Climb && !first.CanAskChick && !first.Confirmed,
            "no second click after a real dialogue while completion lags");
        check(Tick(first, true, true) == RescueStep.Hold && Tick(first) == RescueStep.Succeeded,
            "a game result is required and survives the end of dialogue");
    }
}
