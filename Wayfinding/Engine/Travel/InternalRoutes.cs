using System.Numerics;
using MappingTheRealm.Ipc;
using MappingTheRealm.Navigation;

namespace MappingTheRealm;

// The host is the only consumer. No IPC channel, additional plugin entry or command registration.
internal sealed partial class TravelHost
{
    private const string Owner = "GildedWake";
    private static readonly MovementOptions Queue = new() { QueueIfBusy = true };

    internal Exception? StartupFailure => navigator?.Exception?.GetBaseException();
    internal bool Moving => localNavigation.IsPathRunning;
    internal bool Searching => localNavigation.IsSearching;
    internal bool WaitingForMesh => NavigationStatus() == "WaitingForMesh";
    internal bool CanFlyHere => Svc.Objects.LocalPlayer != null && TravelPlayer.CanFly;
    internal float? BuildingProgress => localNavigation.MeshStatus() is { IsBuilding: true, GroundReady: false } mesh
        ? Math.Clamp(mesh.Progress, 0f, 1f) : null;

    internal Vector3? GroundAt(Vector3 point, float radius)
        => localNavigation.Floor(Position(point), false, Extent(radius));

    internal async Task<Vector3[]> Calculate(Vector3 from, Vector3 to, bool fly, CancellationToken token)
        => (await QueryPathAsync(from, to, fly, token)).ToArray();

    internal Task Go(Vector3 point)
        => Move(Owner, [Position(point)], false, true, Queue);

    internal Task Within(uint territory, Vector3 center, float radius, bool local = false)
    {
        var options = local ? Queue with { StayInZone = true, LandAndDismount = true } : Queue;
        Position(center);
        Extent(radius);
        return RunRouteAsync(Owner, "PathToArea", $"{territory} {center} ±{radius}",
            (nav, token) => nav.PathToAreaAsync(territory, center, radius, true, token, local),
            options, new(territory, center, Radius: radius, IncludeHeight: true));
    }

    internal Task Interactable(uint territory, Vector3 position, uint baseId)
        => RunRouteAsync(Owner, "PathToInteractable", $"{baseId} in {territory}",
            (nav, token) => nav.PathToInteractableAsync(territory, Position(position), baseId, token,
                MovementOptions.ResolveInteractionRange(Queue, 0f)), Queue, new(territory, position, baseId, 0f));

    internal Task NearestObject(uint[] objectIds)
    {
        var ids = objectIds.ToArray();
        return RunRouteAsync(Owner, "PathToNearestEobj", string.Join(", ", ids),
            (nav, token) => nav.PathToNearestActorAsync(ids, ActorSearch.Eobj, token,
                MovementOptions.ResolveInteractionRange(Queue)), Queue, new(Ids: ids));
    }
}
