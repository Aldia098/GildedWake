extern alias Wayfinding;
using Nav = Wayfinding::MappingTheRealm.Navigation;
using Travel = Wayfinding::MappingTheRealm.TravelHost;
using System;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using ENpcBase = Lumina.Excel.Sheets.ENpcBase;
namespace Saucy.IPC;

internal static class MappingTheRealm
{
    private static Nav.NavigationSession? session;
    private static Nav.NavigationStorage? storage;
    private static Exception? failure;
    private static long lastUse;
    private static uint lastTerritory;
    private const long KeepWarmMs = 120000;
    private static Task npcWalk = Task.CompletedTask;
    private static CancellationTokenSource? npcWalkCancel;

    // Inspecting a status or opening the guide must not start a map build.
    public static bool Available => failure == null;
    internal static string Status => failure != null ? "初始化失败" : session == null ? "待命" :
        IsWaitingForMap() || MapProgress != null ? "准备地图" : IsPathing() ? "移动中" : "就绪";

    private static Travel Routes
    {
        get
        {
            if (session != null) return session.Travel;
            if (failure != null) throw new InvalidOperationException("内置寻路不可用，请查看日志。", failure);
            try
            {
                // Every route, including NPC approaches scheduled by IFramework.Run, uses
                // the host's existing service set. Only route state is created on demand.
                var plugin = Svc.PluginInterface;
                var startedAt = Environment.TickCount64;
                Svc.Log.Information($"[夜航] 初始化内置寻路，区域 {Svc.ClientState.TerritoryType}。");
                storage = new Nav.NavigationStorage(plugin);
                Nav.NavigationPreferences.Current.Movement.CancelOnInput = true;
                session = new Nav.NavigationSession(plugin, storage);
                lastUse = Environment.TickCount64;
                lastTerritory = Svc.ClientState.TerritoryType;
                session.Update(Svc.Framework);
                Svc.Log.Information($"[夜航] 内置寻路已就绪，耗时 {Environment.TickCount64 - startedAt} ms。");
                return session.Travel;
            }
            catch (Exception ex)
            {
                Fault(ex);
                throw;
            }
        }
    }

    internal static void Tick(IFramework framework)
    {
        if (session == null) return;
        if (!Svc.ClientState.IsLoggedIn)
        {
            Shutdown();
            return;
        }
        try
        {
            if (session.Travel.StartupFailure is { } problem)
            {
                Fault(problem);
                return;
            }
            var now = Environment.TickCount64;
            var here = Svc.ClientState.TerritoryType;
            if (!npcWalk.IsCompleted || session.HasWork)
            {
                lastUse = now;
                lastTerritory = here;
            }
            else if (here != lastTerritory || now - lastUse >= KeepWarmMs)
            {
                // A race or GATE entered while idle does not need a new mesh.
                Shutdown();
                return;
            }
            session.Update(framework);
        }
        catch (Exception ex) { Fault(ex); }
    }

    private static void Fault(Exception ex)
    {
        failure = ex;
        Svc.Log.Error(ex, "[夜航] 内置寻路初始化或运行异常，已停止移动。");
        Shutdown();
        Svc.Chat.PrintError("金碟夜航　内置寻路异常，已停止移动。请查看 /xllog。");
    }

    public static bool IsPathing() => !npcWalk.IsCompleted || session?.Travel is { IsPathing: true } or { Moving: true };
    public static bool IsWaitingForMap() => session?.Travel.WaitingForMesh == true;
    public static bool ShouldDeferHeavyWork() => IsMeshBuilding() || session?.Travel.Searching == true;
    public static bool ShouldDeferDeckOptimizerWork() => ShouldDeferHeavyWork() || session?.Travel.Moving == true;
    private static bool IsMeshBuilding() => MapProgress != null;
    public static float? MapProgress => session?.Travel.BuildingProgress;

    public static Vector3[] SpotsAround(Vector3 npc) =>
        Svc.Objects.LocalPlayer is { } player
            ? StandingSpot.Around(npc, player.Position, StandingSpot.Others(Svc.Objects, player.Position), GetReachableFloor, spot => StandingSpot.Sees(spot, npc), StandingSpot.IsLevel)
            : [];

    private static Vector3? GetReachableFloor(Vector3 position) =>
        session?.Travel.GroundAt(position, StandingSpot.FloorSearch);

    public static Task MoveTo(Vector3 destination) =>
        StartRoute(() => Routes.Go(destination));

    public static Task PathToArea(uint territoryId, Vector3 position, float radius) =>
        StartRoute(() => Routes.Within(territoryId, position, radius));

    public static Task PathToInteractable(uint territoryId, Vector3 position, uint baseId) =>
        StartRoute(() => Svc.Data.GetExcelSheet<ENpcBase>().HasRow(baseId)
            ? StartNpcWalk(territoryId, position)
            : Routes.Interactable(territoryId, position, baseId));

    public static Task PathToNearestEobj(uint[] objectIds) =>
        StartRoute(() => Routes.NearestObject(objectIds));

    private static Task StartNpcWalk(uint territoryId, Vector3 npc)
    {
        npcWalkCancel?.Dispose();
        npcWalkCancel = new();
        var token = npcWalkCancel.Token;
        return npcWalk = Svc.Framework.Run(() => StandingSpot.Walk(
            // GATE NPCs aren't loaded between GATEs, and a route to a missing NPC fails on arrival.
            () => Routes.Within(territoryId, npc, StandingSpot.LookRange),
            IsMeshBuilding,
            () => SpotsAround(npc),
            spot => HasPath(spot, token),
            spot => Routes.Within(territoryId, spot, StandingSpot.Reach, true),
            $"No free spot near the NPC at {npc}.", token), token);
    }

    private static Task<bool> HasPath(Vector3 spot, CancellationToken token) => Svc.Objects.LocalPlayer?.Position is { } here
        ? StandingSpot.HasPath(fly => Routes.Calculate(here, spot, fly, token), spot, Routes.CanFlyHere)
        : Task.FromResult(false);

    private static Task StartRoute(Func<Task> start)
    {
        if (!Available)
        {
            return Task.FromException(new InvalidOperationException("内置寻路不可用。", failure));
        }

        // Without this, a second walk goes on in between the two halves of the first one.
        if (!npcWalk.IsCompleted)
        {
            return Task.FromException(new InvalidOperationException("GildedWake is still walking to an NPC."));
        }

        try
        {
            var route = start();
            route.ContinueWith(static t => _ = t.Exception, TaskContinuationOptions.OnlyOnFaulted);
            return route;
        }
        catch (Exception ex)
        {
            return Task.FromException(ex);
        }
    }

    public static void Stop()
    {
        try
        {
            npcWalkCancel?.Cancel();
            session?.Stop();
        }
        catch (Exception ex)
        {
            Svc.Log.Warning(ex, "内置寻路停止异常。");
        }
    }

    internal static void Shutdown()
    {
        Stop();
        var old = session;
        session = null;
        try { old?.Dispose(); }
        catch (Exception ex) { Svc.Log.Error(ex, "无法完全释放内置寻路。"); }
        finally
        {
            storage?.Dispose();
            storage = null;
            npcWalkCancel?.Dispose();
            npcWalkCancel = null;
        }
    }
}
