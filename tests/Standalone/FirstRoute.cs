// SPDX-License-Identifier: AGPL-3.0-or-later
using System.Numerics;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

// Supply only the service calls reached *before* client memory is needed.
// Do not initialize ECommons or instantiate a Dalamud service in this process.
public class RouteService : DispatchProxy
{
    public Func<MethodInfo, object?[], object?> Call = null!;
    protected override object? Invoke(MethodInfo? method, object?[]? args) => Call(method!, args ?? []);
}

internal sealed partial class Package
{
    private sealed class ReachedCharacterBoundary : Exception;

    internal void CheckFirstRoute(Assembly plugin)
    {
        using var context = EnterContextualReflection();
        var host = Module("ECommons").GetType("ECommons.DalamudServices.Svc", true)!;
        var ipc = plugin.GetType("Saucy.IPC.MappingTheRealm", true)!;
        var saved = new Dictionary<PropertyInfo, object?>();
        void Mock(string name, Func<MethodInfo, object?[], object?> call)
        {
            var property = host.GetProperty(name, Members)!;
            var stub = (RouteService)DispatchProxy.Create(property.PropertyType, typeof(RouteService));
            stub.Call = call;
            saved.Add(property, property.GetValue(null));
            property.SetValue(null, stub);
        }

        var dir = Directory.CreateTempSubdirectory("GildedWake-FirstRoute-");
        int creations = 0, reached = 0;
        Func<Task>? queued = null;
        CancellationToken queuedToken = default;
        TaskCompletionSource posted = null!;
        Task Queue()
        {
            posted = new(TaskCreationOptions.RunContinuationsAsynchronously);
            queued = null;
            // Follow the same StartNpcWalk -> IFramework.Run -> StandingSpot.Walk -> Routes
            // path as travel to the Air Force One NPC from the GATE runner.
            var task = (Task)ipc.GetMethod("StartNpcWalk", Members)!.Invoke(null,
                [144u, new Vector3(-55.109875f, 3.2676394f, -64.57151f)])!;
            if (task.IsCompleted || queued == null || reached != 0 || creations != 0)
                throw new InvalidDataException("NPC navigation did not defer to the framework.");
            return task;
        }
        try
        {
            Mock("Framework", (m, a) =>
            {
                if (m.Name != "Run" || a[0] is not Func<Task> callback)
                    throw new InvalidDataException($"Unexpected framework call: {m.Name}");
                queued = callback;
                queuedToken = (CancellationToken)a[1]!;
                return posted.Task;
            });
            Mock("Log", (_, _) => null);
            Mock("Chat", (_, _) => null);
            Mock("PluginInterface", (m, _) =>
            {
                if (m.Name is "Create" or "Inject" or "CreateAsync" or "InjectAsync")
                {
                    ++creations;
                    throw new InvalidOperationException("Service resolution attempted in the framework callback.");
                }
                return m.Name switch
                {
                    "get_ConfigDirectory" => dir,
                    "get_IsDev" => true,
                    _ => throw new InvalidDataException($"Unexpected plugin call: {m.Name}")
                };
            });
            Mock("ClientState", (m, _) =>
            {
                if (m.Name == "get_TerritoryType") return Convert.ChangeType(144, m.ReturnType);
                if (m.Name != "get_IsLoggedIn") throw new InvalidDataException($"Unexpected client call: {m.Name}");
                ++reached;
                throw new ReachedCharacterBoundary();
            });

            var cancelled = Queue();
            ipc.GetMethod("Stop", Members)!.Invoke(null, null);
            if (!queuedToken.IsCancellationRequested) throw new InvalidDataException("Stop missed a queued walk.");
            // Even a stop that raced with dispatch must prevent new map initialization.
            var stale = queued!;
            posted.SetCanceled(queuedToken);
            if (!cancelled.IsCanceled) throw new InvalidDataException("Queued walk not cancelled.");

            var live = Queue();
            var step = queued!();
            if (creations != 0)
                throw new InvalidDataException("GATE first walk requested fresh Dalamud services on the framework thread.");
            if (!step.IsFaulted || step.Exception!.GetBaseException() is not ReachedCharacterBoundary || reached != 1)
                throw new InvalidDataException("First walk failed to reach the simulated character boundary.", step.Exception);
            posted.SetException(step.Exception.InnerExceptions);
            _ = live.Exception;
            if (!stale().IsCanceled)
                throw new InvalidDataException("Cancelled route callback entered the map loader.");
            CheckRouteAssembly(plugin);
            CheckInputStop();
            if ((bool)ipc.GetProperty("Available", Members)!.GetValue(null)! ||
                (bool)ipc.GetMethod("IsPathing", Members)!.Invoke(null, null)!)
                throw new InvalidDataException("Failed initialization did not disable movement.");
            var retry = (Task)ipc.GetMethod("MoveTo", Members)!.Invoke(null, [Vector3.Zero])!;
            if (!retry.IsFaulted || retry.Exception!.InnerException is not InvalidOperationException { InnerException: ReachedCharacterBoundary })
                throw new InvalidDataException("A second request must return the original startup failure.", retry.Exception);
            if (reached != 1 || creations != 0) throw new InvalidDataException("Failed provider restarted.");
            Console.WriteLine("GATE first walk: stop before dispatch, shared services, no reinjection, failure cleanup passed.");
        }
        finally
        {
            foreach (var (property, value) in saved) property.SetValue(null, value);
            // Only the two empty directories that this test created may be removed.
            var path = Path.Combine(dir.FullName, "Navigation");
            if (Directory.Exists(path)) Directory.Delete(path);
            dir.Delete();
        }
    }

    private void CheckRouteAssembly(Assembly plugin)
    {
        var nav = Module("GildedWake.Navigation");
        var shared = Module("ECommons");
        if (nav.GetName().Version != plugin.GetName().Version)
            throw new InvalidDataException("Mismatched navigation library.");
        foreach (var assembly in new[] { plugin, nav })
        {
            var dependency = assembly.GetReferencedAssemblies().Single(n => n.Name == "ECommons");
            if (dependency.FullName != shared.FullName || LoadFromAssemblyName(dependency) != shared)
                throw new InvalidDataException("Navigation and host must use the same packaged ECommons.");
        }

        // Also cover route entry points that are not exercised by the NPC scenario.
        using var reader = new PEReader(new MemoryStream(files["GildedWake.Navigation.dll"]));
        var metadata = reader.GetMetadataReader();
        foreach (var handle in metadata.MemberReferences)
        {
            var member = metadata.GetMemberReference(handle);
            if (member.Parent.Kind != HandleKind.TypeReference) continue;
            var type = metadata.GetTypeReference((TypeReferenceHandle)member.Parent);
            if (metadata.StringComparer.Equals(type.Name, "IDalamudPluginInterface") &&
                metadata.GetString(member.Name) is "Create" or "Inject" or "CreateAsync" or "InjectAsync")
                throw new InvalidDataException("Navigation must not acquire its own Dalamud services.");
        }
    }
}
