using System.Numerics;
using Saucy;
using SirenBox.LeapOfFaith;
using SirenBox.LeapOfFaith.Nav;

internal static class StartChecks
{
    // Run the actual asynchronous planner through its first Jump request.
    // The client supplies flat approach motion only. Terrain checks cover the flight separately.
    internal static void Run(RescueSite site, PackedCourse map, bool jog, Action<bool, string> check)
    {
        using var climb = new RescueClimb(site);
        long tick = 10;
        var feet = site.Summit - new Vector3(0, 8, 0);
        check(site.NearCourse(feet) && map.Graph.Nearest(feet, 1.5f, 1.2f) == null, "unmapped in-bounds position");
        void Update()
        {
            Svc.Objects.LocalPlayer!.Position = feet;
            var stop = climb.Tick(feet, tick, 485, false, jog);
            if (stop != null) throw new InvalidOperationException(stop);
        }
        void WaitForPlan()
        {
            Update();
            check(SpinWait.SpinUntil(() =>
            {
                Update();
                return climb.Jumps > 0 || climb.Message.StartsWith("未识别到平台");
            }, 5000), "plan finished");
        }
        WaitForPlan();
        var count = Svc.Log.Messages.Count;
        for (var i = 0; i < 20; i++) { tick += 1000; Update(); }
        check(count == Svc.Log.Messages.Count && Movement.Current == null, "no stationary retry loop or timeout");
        feet = site == RescueSite.Colossus ? new Vector3(41.7732f, 13.0768f, 52.9709f) : new Vector3(-23.74f, 5.62f, -47.26f);
        var route = RescueSite.Planner(map).Plan(feet, new HashSet<int>(), 485)!;
        var launch = route.Legs.OfType<Leg.Jump>().First().Leap;
        WaitForPlan();
        check(climb.Jumps == route.Jumps && climb.Jumps > 0, "runner accepted plan");
        var movement = Movement.Current!;
        float speed = 0;
        const int fps = 60;
        // Four successive fuses close the approach for longer than the old
        // 9.5s timeout. Spent actors remain in the table throughout the run.
        var directionToFirst = Vector3.Normalize(route.Legs.OfType<Leg.Walk>().First().Points[0] - feet);
        var danger = feet + directionToFirst * 3.2f;
        var before = Svc.Log.Messages.Count;
        const int wait = 12;
        for (var f = 0; f < fps * wait; f++)
        {
            MotionRecorder.Time = (double)f / fps;
            tick += 17;
            if (f % (fps * 3) == 0)
                RescueWorld.Bombs.Add(new((uint)f + 1, danger, RescueBomb.NameId, 44, 44, false));
            if (f >= fps * 4 && f % (fps * 3) == fps * 3 / 2)
                RescueWorld.Bombs[^2] = RescueWorld.Bombs[^2] with { Hp = 0 };
            Update();
            if (!climb.WaitingForBlast || movement.Direction != null || movement.JumpRequests != 0)
                throw new Exception($"moved during a blocked approach at frame {f}");
        }
        check(Svc.Log.Messages.Count == before + 1 && climb.Message.Contains("已等 12 秒") &&
            climb.Message.Contains("自动继续"), "elapsed status without a log flood or timeout");
        RescueWorld.Bombs[^1] = RescueWorld.Bombs[^1] with { Dead = true };
        for (var f = 1; f < fps * 10 && movement.JumpRequests == 0; f++)
        {
            MotionRecorder.Time = wait + (double)f / fps;
            tick += 17;
            Update();
            if (movement.Direction is not { } direction || direction.LengthSquared() < 1e-5f)
            {
                speed = 0;
                continue;
            }
            speed = Math.Min(map.Graph.Speed, speed + JumpPhysics.Acceleration / fps);
            var delta = Vector2.Normalize(direction) * (speed / fps);
            feet += new Vector3(delta.X, 0, delta.Y);
        }
        check(!climb.WaitingForBlast && Svc.Log.Messages.Count == before + 2, "one automatic resumption");
        RescueWorld.Bombs.Clear();
        check(movement.JumpRequests == 1 && speed > 0 &&
            Vector2.Distance(new(feet.X, feet.Z), new(launch.Stand.X, launch.Stand.Z)) < 1.5f,
            $"runner launches near first takeoff {site.Key} {feet} vs {launch.Stand}");
        // The summit check can consume a landing before the runner gets to
        // advance. Only the current jump counts, even on repeated release.
        climb.Release(landedAtSummit: true);
        climb.Release(landedAtSummit: true);
        check(climb.Landed == 1 && climb.Jumps == 1, "keep last landing once through the summit dialogue");
        check(movement.Direction == null, "release clears movement");
    }
}

namespace Saucy
{
    internal static class RescueWorld
    {
        internal static readonly List<RescueBomb> Bombs = [];
        internal static void ReadBombs(RescueSite site, List<RescueBomb> samples)
        {
            foreach (var bomb in Bombs)
                if (site.NearCourse(bomb.Pos)) samples.Add(bomb);
        }
    }
}
