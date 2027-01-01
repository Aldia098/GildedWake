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
        feet = site == RescueSite.Colossus ? new Vector3(41.7732f, 13.0768f, 52.9709f) : map.Course.Start;
        var route = RescueSite.Planner(map).Plan(feet, new HashSet<int>(), 485)!;
        var launch = route.Legs.OfType<Leg.Jump>().First().Leap;
        WaitForPlan();
        check(climb.Jumps == route.Jumps && climb.Jumps > 0, "runner accepted plan");
        var movement = Movement.Current!;
        float speed = 0;
        const int fps = 60;
        for (var f = 1; f < fps * 10 && movement.JumpRequests == 0; f++)
        {
            MotionRecorder.Time = (double)f / fps;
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
        check(movement.JumpRequests == 1 && speed > 0 &&
            Vector2.Distance(new(feet.X, feet.Z), new(launch.Stand.X, launch.Stand.Z)) < 1.5f,
            $"runner launches near first takeoff {site.Key} {feet} vs {launch.Stand}");
        climb.Release();
        check(movement.Direction == null, "release clears movement");
    }
}

namespace Saucy
{
    internal sealed class RescueHazards
    {
        internal bool Wait(RescueSite site, Runner runner, Vector3 feet, bool air, long tick) => false;
    }
}
