// SPDX-License-Identifier: AGPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading.Tasks;
using SirenBox.LeapOfFaith;
using SirenBox.LeapOfFaith.Nav;

namespace Saucy;

internal sealed class RescueClimb(RescueSite site) : IDisposable
{
    private sealed record Plan(PackedCourse? Map, RoutePlanner? Planner, Route? Route, Exception? Error = null);
    private readonly RescueHazards hazards = new();
    private Movement? movement;
    private Runner? runner;
    private PackedCourse? map;
    private RoutePlanner? planner;
    private Route? route;
    private Task<Plan>? planning;
    private long restUntil, waitSince = -1, shownSeconds;
    private Vector3? unmatched;
    private bool jog;
    private Vector3 origin;
    private int failures;
    private int previousJumps;
    private long closingSince = -1, stillSince = -1;
    private Vector3 stopPoint;

    internal string Message { get; private set; } = "正在确认落脚点";
    internal int Jumps => previousJumps + (route?.Jumps ?? 0);
    internal int Landed => previousJumps + (runner is { State: RunState.Running } r ?
        route?.LandedJumps(r.Remaining) ?? 0 : 0);
    internal bool WaitingForBlast => waitSince >= 0;
    internal bool Manual => movement?.UserInput == true;

    private static Plan Compute(RescueSite site, Vector3 pos, bool jog, long remaining, PackedCourse? cached, RoutePlanner? earlier)
    {
        try
        {
            var course = cached ?? site.Load(jog);
            if (course == null) return new(null, null, null);
            var solver = earlier ?? RescueSite.Planner(course);
            return new(course, solver, solver.Plan(pos, new HashSet<int>(), Math.Max(1, remaining - 3)));
        }
        catch (Exception ex) { return new(null, null, null, ex); }
    }

    internal void Release(bool landedAtSummit = false)
    {
        // A plan is pure and has no actuator. A discarded plan must never start its own run.
        if (planning != null) { planning = null; planner = null; }
        // The session checks summit arrival before Runner sees the first
        // grounded frame. Count that last crossing once, even with no walk off.
        previousJumps = Landed + (landedAtSummit && runner is { State: RunState.Running, CommittedJump: true } ? 1 : 0);
        route = null;
        runner?.Cancel();
        movement?.Release();
        closingSince = stillSince = -1;
        hazards.Reset();
        waitSince = -1;
        shownSeconds = 0;
    }

    // Finish on the summit itself. A general route to the NPC could take us
    // down to the desk again, and the ordinary walk runner can jump if stuck.
    internal bool ReadyForChick(Vector3 feet, Vector3? chick, bool inRange, bool retry, long tick)
    {
        const float closer = .65f;
        const int settleMs = 500, walkLimitMs = 1200;
        if (Manual || chick is not { } target || !site.OnSummit(feet) || !site.OnSummit(target) ||
            Math.Abs(feet.Y - target.Y) > .6f)
        {
            movement?.Release();
            stillSince = closingSince = -1;
            Message = "已到顶，正在寻找雏鸟";
            return false;
        }

        var delta = new Vector2(target.X - feet.X, target.Z - feet.Z);
        float distance = delta.Length();
        float stop = retry || !inRange ? closer : RescueSite.ChickReach;
        if (distance > stop)
        {
            stillSince = -1;
            // Only check the part of the path we need to walk. On Corel some
            // points even 1.2 yalms from the marker are over the cliff.
            var end = Vector3.Lerp(feet, target, 1 - stop / distance);
            map ??= site.Load(false);
            if (map == null || !map.Graph.CanStroll(feet, end) || hazards.WaitOnSummit(site, feet, end, tick))
            {
                movement?.Release();
                closingSince = -1;
                Message = "等待通往雏鸟的路安全";
                return false;
            }
            if (closingSince < 0) closingSince = tick;
            if (tick - closingSince >= walkLimitMs)
            {
                movement?.Release();
                Message = "无法继续靠近雏鸟，可手动接管";
                return false;
            }
            (movement ??= new Movement()).Drive(delta / distance);
            Message = retry ? "未收到回应，再走近雏鸟" : "走近迷路的雏鸟";
            return false;
        }

        movement?.Release();
        closingSince = -1;
        // Let the last movement reach the server. Measure from a fixed point
        // rather than comparing adjacent frames at high frame rates.
        if (stillSince < 0 || Vector3.DistanceSquared(stopPoint, feet) > .05f * .05f)
        {
            stillSince = tick;
            stopPoint = feet;
        }
        Message = inRange ? "已走近雏鸟，等待站稳" : "等待雏鸟可交互";
        return inRange && tick - stillSince >= settleMs;
    }

    internal string? Tick(Vector3 feet, long tick, long remaining, bool air, bool fast)
    {
        if (Manual) return "检测到手动移动，已交还控制。";
        if (runner is { State: RunState.Running })
        {
            if (!air && !runner.CommittedJump && jog != fast)
            {
                Release();
                restUntil = tick + 300;
                Message = "跑速变化，重新选落点";
                return null;
            }
            if (hazards.Wait(site, runner, feet, air, tick))
            {
                runner.Hold();
                if (!WaitingForBlast)
                {
                    waitSince = tick;
                    Message = "等待前方炸弹爆炸";
                }
                long seconds = (tick - waitSince) / 1000;
                if (seconds >= 2 && seconds != shownSeconds)
                {
                    if (shownSeconds == 0)
                        Svc.Log.Information($"[小雏鸟] {site.Key} 等待落弹间隙，已跳 {Landed}/{Jumps}，脚下 {feet:F2}，炸弹 {hazards.BlockedAt:F2}");
                    shownSeconds = seconds;
                    Message = $"前方落弹 · 已等 {seconds} 秒，安全后自动继续";
                }
                return null;
            }
            if (shownSeconds > 0)
                Svc.Log.Information($"[小雏鸟] {site.Key} 继续攀登，等待 {(tick - waitSince) / 1000f:F1} 秒");
            waitSince = -1;
            shownSeconds = 0;
            runner.Update();
            if (runner.State == RunState.Running)
            {
                Message = runner.Current is Leg.Jump ? "跳向下一处平台" : "沿平台前进";
                return null;
            }
            if (runner.State == RunState.Failed)
            {
                if (runner.Current is Leg.Jump jump) planner!.ReportFailure(jump);
                else if (runner.Current is Leg.Walk) planner!.ReportFailure(runner.FailedAt);
                previousJumps += route!.LandedJumps(Math.Min(route.Legs.Count, runner.Remaining + 1));
                Svc.Log.Information($"[小雏鸟] {site.Key} {runner.FailedLeg}，{runner.Failure}");
            }
            else previousJumps += route!.Jumps;
            route = null;
            if (++failures > 6) return "多次偏离平台，已交还控制。";
            restUntil = tick + 400;
            Message = "确认落地位置，重新规划";
            return null;
        }

        if (tick < restUntil || air)
        {
            if (air) restUntil = tick + 250;
            return null;
        }
        // A missing node is not a lost session. Stop steering, but let RescueFlow
        // observe a subsequent fall and take the player back to the registration desk.
        // Do not run the same search every frame while the feet are stationary.
        if (unmatched is { } last && jog == fast && Vector3.DistanceSquared(last, feet) < .04f) return null;
        unmatched = null;
        if (planning == null)
        {
            if (jog != fast) { map = null; planner = null; jog = fast; }
            var cached = map;
            var solver = planner;
            origin = feet;
            planning = Task.Run(() => Compute(site, feet, fast, remaining, cached, solver));
            Message = "按当前位置规划路线";
            return null;
        }
        if (!planning.IsCompleted) return null;
        var plan = planning.GetAwaiter().GetResult();
        planning = null;
        if (plan.Error != null) throw new InvalidOperationException("Rescue route", plan.Error);
        if (plan.Map == null) return "营救路线无法读取，已交还控制。";
        map = plan.Map;
        planner = plan.Planner;
        if (Vector3.DistanceSquared(origin, feet) > 0.25f || jog != fast) return null;
        if (plan.Route is not { ReachesGoal: true, Legs.Count: > 0 } path)
        {
            movement?.Release();
            unmatched = feet;
            restUntil = tick + 450;
            Message = "未识别到平台，可移到平台内侧后点「继续营救」";
            Svc.Log.Information($"[小雏鸟] {site.Key} 未找到到顶路线，脚下 {feet:F2}，跑速 {map.Graph.Speed:F1}，剩余 {remaining} 秒");
            return null;
        }
        if (remaining < path.Seconds + 2) return "剩余时间不够到达雏鸟，已交还控制。";
        if (Movement.Walking) return "当前是步行模式，请切回跑步后再开始。";
        movement ??= new Movement();
        runner ??= new Runner(movement) { PreserveTakeoffs = true };
        route = path;
        runner.Start(path.Legs, map.Graph.Speed, $"rescue-{site.Key}-{failures}");
        Svc.Log.Information($"[小雏鸟] {site.Key} 从 {feet:F2} 出发，跑速 {map.Graph.Speed:F1}，{path.Jumps} 跳，预计 {path.Seconds:F1} 秒");
        Message = "开始攀登";
        return null;
    }

    public void Dispose()
    {
        try { Release(); }
        finally { movement?.Dispose(); }
    }
}
