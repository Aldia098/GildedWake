using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Plugin;

using MappingTheRealm.Ipc;
using MappingTheRealm.Navigation;
using MeshStatus = (uint TerritoryId, bool GroundReady, bool FlightReady, bool JumpsReady, bool IsBuilding, float Progress);
using Address = (int Id, string Name, uint TerritoryId, System.Numerics.Vector3 Position, int? Ward);
using WalkableGrid = (System.Numerics.Vector2 Origin, int Size, float[] Heights);

namespace MappingTheRealm;

internal sealed partial class TravelHost
{
    private Task Move(string? owner, Vector3[] points, bool fly, bool plan, Ipc.MovementOptions? options = null)
    {
        if (points.Length == 0) throw new ArgumentException("Supply at least one waypoint.", nameof(points));
        var territory = Svc.ClientState.TerritoryType;
        return RunRouteAsync(owner, plan ? "MoveTo" : "MoveAlongPath", points[^1].ToString(),
            (_, token) => localNavigation.FollowAsync(territory, points, fly, plan, token), options, new(territory, points[^1], Fly: fly, Points: points.ToArray()));
    }

    private async Task<List<Vector3>> QueryPathAsync(Vector3 from, Vector3 to, bool fly, CancellationToken token, bool walkOnly = false, float maxDrop = 0)
    {
        using var request = CancellationTokenSource.CreateLinkedTokenSource(token, lifetime.Token);
        return await localNavigation.Pathfind(Position(from), Position(to), fly, request.Token, walkOnly: walkOnly, maxDrop: maxDrop);
    }

    private string NavigationStatus()
    {
        if (Stopping) return "Stopping";
        if (localNavigation.IsPathRunning) return Svc.Condition[ConditionFlag.InFlight] ? "Flying" : "Walking";
        if (localNavigation.IsSearching) return "Pathfinding";
        if (!IsPathing) return "Idle";
        if (!localNavigation.IsReady) return "WaitingForMesh";
        return UiCurrentCommand?.Type switch
        {
            MappingCommandType.Teleport => "Teleporting",
            MappingCommandType.WaitForTerritory => "WaitingForTerritory",
            null or MappingCommandType.None => "Planning",
            var type => type.ToString()!
        };
    }

    private static Vector3 Position(Vector3 p) => float.IsFinite(p.X) && float.IsFinite(p.Y) && float.IsFinite(p.Z)
        ? p : throw new ArgumentOutOfRangeException(nameof(p));

    private static float Extent(float range) => float.IsFinite(range) && range >= 0
        ? range : throw new ArgumentOutOfRangeException(nameof(range));
}
