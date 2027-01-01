// SPDX-License-Identifier: AGPL-3.0-or-later
using System.Numerics;
using Saucy;
using SirenBox.LeapOfFaith;
using SirenBox.LeapOfFaith.Nav;

internal static class BombChecks
{
    internal static void Run(Action<bool, string> check)
    {
        var site = RescueSite.Corel;
        Vector3 feet = new(-23.74f, 5.62f, -47.26f);
        var ahead = -Vector3.UnitZ;
        var goal = feet + ahead * 8;
        var front = new RescueBomb(52, feet + ahead * 3.7f, RescueBomb.NameId, 44, 44, false);
        var rear = front with { Id = 53, Pos = feet - ahead * 1.7f };
        check(front.Live && !(front with { Hp = 0 }).Live && !(front with { Dead = true }).Live &&
            !(front with { Name = 2000 }).Live, "ignore spent actors and other NPCs");
        check((front with { Hp = 0, MaxHp = 0 }).Live, "unread HP is not proof of death");
        check(front.Blocks(feet, goal, false) && front.Blocks(feet, feet + ahead * 5, true), "unsafe walk and landing");
        check(!front.Covers(goal) && front.Blocks(feet, goal, true), "unsafe crossing with a clear landing");
        var beside = front with { Pos = goal + Vector3.UnitX * 2.8f };
        check(!beside.Covers(goal) && beside.Blocks(feet, goal, true), "allow landing drift before another jump");
        check(!front.Blocks(feet + Vector3.UnitY * 3, goal + Vector3.UnitY * 3, true) &&
              !front.Blocks(feet, feet + new Vector3(5, 0, -5), true), "other platform and oblique path");
        check(!(front with { Pos = feet + ahead * 6 }).Blocks(feet, goal, false), "distant bomb does not block entire walk");

        Svc.Objects.LocalPlayer!.Position = feet;
        using var movement = new Movement();
        var runner = new Runner(movement) { PreserveTakeoffs = true };
        runner.Start([new Leg.Walk([goal])], 6, "rescue-test");
        var hazards = new RescueHazards();
        var actors = RescueWorld.Bombs;
        bool Wait(long ms, bool air = false) => hazards.Wait(site, runner, feet, air, ms);
        actors.Add(front);
        check(Wait(0) && !Wait(10, true), "guard unknown fuse on entry, never brake in air");
        actors.Add(rear with { Pos = feet - ahead * 2.25f });
        check(Wait(100), "clearance behind cannot push feet into an active explosion ahead");
        actors.Reverse();
        check(Wait(200), "object table order does not change the decision");
        actors[0] = rear;
        check(!Wait(300), "escape immediate danger at feet");
        actors[0] = rear with { Dead = true };
        check(Wait(400), "a spent bomb behind does not cancel protection");
        actors[1] = front with { Hp = 0 };
        check(!Wait(500), "resume while spent actor is still present");

        actors[1] = front;
        check(!Wait(600), "a new nearby bomb has a short approach window");
        for (int t = 700; t < 1600; t += 100) Wait(t, true);
        check(Wait(1600), "track a live fuse through the flight");
        actors[0] = rear;
        for (int t = 1700; t <= 4200; t += 100)
            if (!Wait(t)) throw new Exception("newer bomb displaced an older one");
        check(!Wait(4400), "get clear before the second bomb explodes");
        actors.RemoveAt(0);
        check(Wait(4500), "removing one bomb does not clear the other");
        for (int t = 4600; t < 7500; t += 100) Wait(t);
        check(Wait(7500) && !Wait(7600), "stale actor cannot block indefinitely");
        actors[0] = front with { Id = 99 };
        check(!Wait(7700) && Wait(8400), "observation gap invalidates the approach window");
        hazards.Reset();
        actors[0] = front;
        check(Wait(8500), "session reset forgets previously spent bombs");
        actors.Clear();
        runner.Cancel();

        // The rescue runner stops at the takeoff. Only the jump crosses the
        // hazard, so walking to the safe takeoff first must stay possible.
        var takeoff = feet + ahead * .5f;
        var leap = new Leap(takeoff, new(0, -1), 6, feet + ahead * 5, .8f, 1);
        var jump = new Leg.Jump(leap, 0, 1);
        runner.Start([new Leg.Walk([takeoff]), jump], 6, "rescue-takeoff");
        actors.Add(front);
        hazards.Reset();
        check(!Wait(9000), "walk to clear takeoff");
        runner.Cancel();
        runner.Start([jump], 6, "rescue-jump");
        check(Wait(9100) && !Wait(9150, true), "check crossing before the jump, not in flight");
        runner.Cancel();
        actors.Clear();

        // First bomb lies beyond this jump. It still matters if a new one
        // appears on the landing and there is no space to wait between them.
        runner.Start([jump], 6, "rescue-overlap");
        hazards.Reset();
        var far = front with { Id = 54, Pos = feet + ahead * 8.35f };
        actors.Add(far);
        for (int t = 0; t < 600; t += 100) check(!Wait(t), "clear approach beside a distant blast");
        actors.Add(front);
        check(Wait(600), "do not enter a fresh overlapping blast while the exit is blocked");
        actors.Reverse();
        check(Wait(700), "overlap does not depend on scan order");
        actors[1] = far with { Hp = 0 };
        check(!Wait(800), "fresh landing opens as soon as the earlier blast clears");
        check(!front.Overlaps(far with { Pos = far.Pos + Vector3.UnitY * 3 }), "different elevations stay independent");
        actors.Clear();
        runner.Cancel();

        // At 20 fps a full-speed step is longer than the stop area. Exercise
        // the turn and bomb look-ahead before the old heading can persist.
        var corner = feet + Vector3.UnitX * .2f;
        runner.Start([new Leg.Walk([corner, corner + ahead * .1f, goal])], 6, "rescue-turn");
        hazards.Reset();
        actors.Add(front);
        check(Wait(9200), "look through short waypoints to the hazard after a bend");
        actors.Clear();
        check(!Wait(9300), "bend opens");
        runner.Update();
        check(movement.Direction is { Y: < 0, X: 0 }, "turn immediately at the bend");
        runner.Cancel();

        runner.Start([new Leg.Walk([feet + ahead * .55f]), jump], 6, "rescue-brake");
        runner.Update();
        Svc.Objects.LocalPlayer.Position = feet + ahead * .30f;
        MotionRecorder.Time = .05;
        runner.Update();
        check(movement.Direction == null && runner.Current is Leg.Walk, "brake before crossing the takeoff");
        MotionRecorder.Time = .10;
        runner.Update();
        check(movement.Direction is { Y: < 0 }, "finish the approach from rest");
        runner.Cancel();
    }
}
