namespace MappingTheRealm;

// Lifetime is scoped to the host. Do not read or save an independent plugin configuration.
internal sealed class MappingPluginConfiguration : Navigation.Settings.WorldTravelSettings
{
    public string MeshFolder { get; set; } = "";
    public string Language { get; set; } = "zh-Hans";
    public Dictionary<string,Ipc.MovementOptions> Profiles { get; set; } = [];
    public uint WorldVisitAetheryte { get; set; } = 8;
}
