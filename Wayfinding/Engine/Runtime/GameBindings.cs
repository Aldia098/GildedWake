using Dalamud.Plugin;
using InteropGenerator.Runtime;
using MappingTheRealm.WorldTravel;
using System;
using System.IO;

namespace MappingTheRealm.Navigation;

internal static class GameBindings
{
    internal static string GameVersion { get; private set; } = "";

    internal static void Initialize(IDalamudPluginInterface plugin)
    {
        plugin.ConfigDirectory.Create();
        _ = plugin.Create<Svc>() ?? throw new InvalidOperationException("Dalamud services unavailable.");

        var version = MappingNavigator.ReadGameVersion(Svc.Data.GameData.DataPath.FullName);
        GameVersion = version;
        // Dalamud owns the client bindings. Never reset the process-wide resolver.
    }
}
