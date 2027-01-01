using System.Numerics;
using SirenBox.LeapOfFaith;
using SirenBox.LeapOfFaith.Nav;
using Dalamud.Game.ClientState.Conditions;

internal static class RetryChecks
{
    // Use the actual graph and one reproducible trophy arrangement on each map.
    // These are injected faults, not a recording of a player's path.
    public static void Map(NavGraph graph, Course course, Route first, Action<bool,string> check)
    {
        RoutePlanner NewPlanner()
        {
            var plan = new RoutePlanner(graph, course);
            foreach (var fix in Correction.Load(course.ContentId)) plan.Apply(fix);
            return plan;
        }
        bool Original(Leg.Jump j) => graph.EdgesOf(j.From).Any(e => e.Target == j.To && e.Leap == j.Leap);
        var jumps = first.Legs.OfType<Leg.Jump>().ToList();
        var failed = jumps.FirstOrDefault(j => !Original(j)) ?? jumps.First();
        var retry = NewPlanner();
        for (int attempt = 1; attempt <= 3; ++attempt)
        {
            retry.ReportFailure(failed);
            var next = retry.Plan(course.Start, new HashSet<int>(), 560 - 15 * attempt)!;
            check(next is { ReachesGoal: true }, $"retry goal {course.ContentId}/{attempt}");
            foreach (var j in next!.Legs.OfType<Leg.Jump>().Where(j => RoutePlanner.SameLanding(j.Leap.Landing, failed.Leap.Landing)))
                check(j.Settle && Original(j), $"modified takeoff on repeat {course.ContentId}/{j.From}");
        }

        var longest = Walks(first, course.Start).MaxBy(s => Vector3.DistanceSquared(s.A, s.B));
        var obstacle = Vector3.Lerp(longest.A, longest.B, .5f);
        var detour = NewPlanner();
        detour.ReportFailure(obstacle);
        var route = detour.Plan(course.Start, new HashSet<int>(), 540)!;
        check(route is { ReachesGoal: true }, $"walk detour {course.ContentId}");
        foreach (var (a, b) in Walks(route!, course.Start))
        {
            var line = b - a;
            if (line.LengthSquared() < 0.01f) continue;
            var t = Math.Clamp(Vector3.Dot(obstacle - a, line) / line.LengthSquared(), 0, 1);
            check(Vector3.Distance(obstacle, a + t * line) >= .30f, $"shortcut crossed hazard {course.ContentId}/{a}/{b}");
        }
    }

    private static IEnumerable<(Vector3 A, Vector3 B)> Walks(Route route, Vector3 from)
    {
        foreach (var leg in route.Legs)
        {
            if (leg is Leg.Walk walk)
                foreach (var to in walk.Points)
                {
                    yield return (from, to);
                    from = to;
                }
            else if (leg is Leg.Jump jump) from = jump.Leap.Landing;
            else if (leg is Leg.Ride ride) from = ride.Launch.Landing;
        }
    }

    public static void Run(Action<bool,string> check)
    {
        var report = new RunReport();
        check(report.Total == 0 && report.Summary == "无失误", "fresh report");
        check(report.MissedLanding(-1, default) == 0 && report.MissedLanding(1, default) == 1 &&
              report.MissedLanding(1, new(0, 3, 0)) == 1 && report.MissedLanding(1, new(4, 0, 0)) == 1 &&
              report.MissedLanding(2, default) == 1 && report.MissedLanding(1, new(0, 0, .5f)) == 2 &&
              report.MissedLanding(1, default) == 3, "different levels, destinations and medals must not be pooled");
        for (int i = 0; i < 26; ++i)
            report.Record(i % 2 == 0 ? RunProblem.Walk : RunProblem.Landing);
        check(report.Total == 26 && report.Summary.Contains("步行受阻 13") &&
              report.Summary.Contains("落点异常 13") && !report.Summary.Contains("掉落"), "failed legs are not all falls");

        var movement = new Movement();
        var runner = new Runner(movement);
        var walk = new Leg.Walk([Vector3.Zero]);
        var jump = new Leg.Jump(new(Vector3.Zero, Vector2.UnitX, 6, new(5, 0, 0), .7f, 1), 1, 2);
        void Tick(double elapsed, float x, bool air = false)
        {
            MotionRecorder.Time = elapsed;
            Svc.Objects.LocalPlayer!.Position = new(x, 0, 0);
            Svc.Condition[ConditionFlag.Jumping] = air;
            runner.Update();
        }
        foreach (bool retry in new[] {false, true})
        {
            runner.Start([walk, jump with { Settle = retry }], 6, "approach");
            Tick(0, -.3f);
            Tick(.05, 0);
            check(retry ? runner.Current is Leg.Walk && movement.Direction == null : runner.CommittedJump,
                "only the retry brakes before a full speed jump");
            if (retry)
            {
                Tick(.07, 0);
                check(runner.Current is Leg.Jump && !runner.CommittedJump, "wait until stopped");
            }
            runner.Cancel();
        }
        runner.Start([walk], 6, "blocked");
        Tick(0, -2);
        Tick(1, -2);
        Tick(2, -2);
        check(runner.State == RunState.Failed && runner.Problem == RunProblem.Walk && runner.Stuck, "walk failure");
        runner.Start([walk], 6, "warp");
        Tick(0, -2); Tick(.05, -12);
        check(runner.State == RunState.Failed && runner.Problem == RunProblem.Fall && !runner.Stuck, "return to start");
        runner.Start([jump], 6, "no lift");
        Tick(0, 0); Tick(.4, 0); Tick(1.2, 0);
        check(runner.State == RunState.Failed && runner.Problem == RunProblem.Takeoff, "no lift");
        runner.Start([jump], 6, "bad landing");
        Tick(0, 0); Tick(.4, 0); Tick(.45, .5f, true); Tick(1.1, 2); Tick(1.2, 2);
        check(runner.State == RunState.Failed && runner.Problem == RunProblem.Landing, "short jump");
        runner.Start([jump], 6, "ok");
        Tick(0, 0); Tick(.4, 0); Tick(.45, .5f, true); Tick(1.1, 5); Tick(1.2, 5); Tick(1.25, 5);
        check(runner.State == RunState.Done && string.IsNullOrEmpty(runner.Failure), "success after failures");
    }
}
