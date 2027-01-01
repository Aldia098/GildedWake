// SPDX-License-Identifier: AGPL-3.0-or-later
using System.Collections;
using System.IO.Compression;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Runtime.Loader;
using System.Text.Json;

// Only the zip, the supplied Dalamud developer folder and the standard .NET runtime are on
// the load path. We never instantiate a plugin, a framework service, or a live game binding.
internal sealed partial class Package : AssemblyLoadContext, IDisposable
{
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    private readonly Dictionary<string, byte[]> files = new(StringComparer.OrdinalIgnoreCase);
    private readonly string host;
    private readonly string? extracted;
    private static readonly HashSet<string> Binaries = new(StringComparer.OrdinalIgnoreCase)
    {
        "GildedWake", "GildedWake.Navigation", "ECommons", "ZstdSharp", "NAudio",
        "NAudio.Asio", "NAudio.Core", "NAudio.Midi", "NAudio.Wasapi", "NAudio.WinForms", "NAudio.WinMM"
    };

    public Package(string archive, string dalamudHome, string? directory) : base("GildedWake offline", isCollectible: true)
    {
        host = Path.GetFullPath(dalamudHome);
        extracted = directory == null ? null : Path.GetFullPath(directory);
        using var zip = ZipFile.OpenRead(archive);
        foreach (var entry in zip.Entries)
        {
            string path = entry.FullName.Replace('\\', '/');
            if (path.Split('/').Any(e => e is "" or "." or ".." || e.Contains(':')) || files.ContainsKey(path))
                throw new InvalidDataException($"Ambiguous archive entry {path}");
            using var input = entry.Open();
            using var stream = new MemoryStream();
            input.CopyTo(stream);
            var bytes = stream.ToArray();
            if (extracted != null && !bytes.AsSpan().SequenceEqual(File.ReadAllBytes(Path.Combine(extracted, path))))
                throw new InvalidDataException($"Extracted file mismatch {path}");
            if (path is "GildedWake.dll" or "GildedWake.Navigation.dll")
            {
                string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                if (profile.Length > 0 && (bytes.AsSpan().IndexOf(System.Text.Encoding.UTF8.GetBytes(profile + "\\")) >= 0 ||
                    bytes.AsSpan().IndexOf(System.Text.Encoding.Unicode.GetBytes(profile + "\\")) >= 0))
                    throw new InvalidDataException($"Local build profile in {path}");
                CheckEmbeddedPaths(bytes, path);
            }
            files.Add(path, bytes);
            if (path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            {
                if (path is "de/GildedWake.resources.dll" or "fr/GildedWake.resources.dll" or
                    "ko/GildedWake.resources.dll" or "ja/GildedWake.resources.dll" or
                    "zh-Hans/GildedWake.resources.dll" or "zh-Hant/GildedWake.resources.dll") continue;
                if (path.Contains('/') || !Binaries.Contains(Path.GetFileNameWithoutExtension(path)))
                    throw new InvalidDataException($"Unexpected DLL {path}");
            }
            else if (Path.GetExtension(path).ToLowerInvariant() is not (".json" or ".mp3" or ".png" or ".txt" or ".md")
                && path != "licenses/LICENSE")
                throw new InvalidDataException($"Unexpected file {path}");
        }
        foreach (var binary in Binaries)
            if (!files.ContainsKey(binary + ".dll")) throw new InvalidDataException($"Missing {binary}");
    }

    // Portable PDBs compress and segment document paths. A string scan of the DLL misses them.
    private static void CheckEmbeddedPaths(byte[] bytes, string path)
    {
        using var pe = new PEReader(new MemoryStream(bytes, writable: false));
        foreach (var entry in pe.ReadDebugDirectory())
        {
            if (entry.Type != DebugDirectoryEntryType.EmbeddedPortablePdb) continue;
            using var symbols = pe.ReadEmbeddedPortablePdbDebugDirectoryData(entry);
            var reader = symbols.GetMetadataReader();
            foreach (var handle in reader.Documents)
            {
                var source = reader.GetString(reader.GetDocument(handle).Name);
                if (Path.IsPathFullyQualified(source) && !source.StartsWith("/_/", StringComparison.Ordinal))
                    throw new InvalidDataException($"Unmapped source path in {path} ({Path.GetFileName(source)})");
            }
        }
    }

    protected override Assembly? Load(AssemblyName name)
    {
        var simple = name.Name!;
        if (simple is "netstandard" or "mscorlib" or "WindowsBase" or "Microsoft.CSharp" || simple.StartsWith("System.")) return null;
        var file = (string.IsNullOrEmpty(name.CultureName) ? "" : name.CultureName + "/") + simple + ".dll";
        if (files.TryGetValue(file, out var bytes))
            return extracted == null ? LoadFromStream(new MemoryStream(bytes)) : LoadFromAssemblyPath(Path.Combine(extracted, file));
        if (Binaries.Contains(simple)) throw new FileNotFoundException($"Required package file {file} missing");
        string service = Path.Combine(host, file);
        return File.Exists(service) ? LoadFromAssemblyPath(service) : null;
    }

    private Assembly Module(string name) => LoadFromAssemblyName(new AssemblyName(name));

    // Check the shipping DLL as well as the renderer used in the interaction tests.
    // A second settings panel or stale entry switch can hide behind a working guide.
    private static void CheckGuide(Assembly plugin)
    {
        string[] removed = ["Saucy.PluginUI+Page", "Saucy.SaucyTheme", "Saucy.SaucyWidgets",
            "Genesis.SideMenu", "Genesis.ThemeChoice", "Saucy.TripleTriad.TriadSettingsUi"];
        foreach (var name in removed)
            if (plugin.GetType(name) != null) throw new InvalidDataException($"Legacy UI shipped: {name}");

        var config = plugin.GetType("Saucy.Configuration", true)!;
        foreach (var name in new[] { "StarryLayout", "MenuCollapsed", "UseDalamudTheme", "SelectedTheme" })
            if (config.GetMember(name, Members).Length != 0)
                throw new InvalidDataException($"Obsolete layout option shipped: {name}");

        var ui = plugin.GetType("Saucy.PluginUI", true)!;
        if (ui.GetMethod("DrawGuidePage", Members) == null || ui.GetProperty("UsingGuide", Members) != null)
            throw new InvalidDataException("Expected one guide routing path");

        var view = ui.GetNestedType("StarryView", BindingFlags.NonPublic)!;
        var renderers = view.GetMethods(Members).Select(m => m.Name).ToHashSet();
        string[] required = ["SettingsPage", "TimelinePage", "TourPage", "ActivityPage", "ClimbPage",
            "RaceDesk", "RaceOptionsPage", "StableDesk", "DocumentsPage", "MachinePage", "TypingPage",
            "MahjongPage", "ScratchPage", "LotteryPage", "DuelPage", "DeckPage", "CardEvent",
            "About", "Directory", "StatsPage"];
        foreach (var method in required)
            if (!renderers.Contains(method)) throw new InvalidDataException($"Guide renderer missing: {method}");
        Console.WriteLine("Single guide UI, module renderers and retired layout switches verified.");
    }

    public Assembly CheckPlugin()
    {
        var plugin = Module("GildedWake");
        using var manifest = JsonDocument.Parse(files["GildedWake.json"]);
        var root = manifest.RootElement;
        if (root.GetProperty("InternalName").GetString() != plugin.GetName().Name ||
            root.GetProperty("AssemblyVersion").GetString() != plugin.GetName().Version!.ToString() ||
            root.GetProperty("DalamudApiLevel").GetInt32() != 15)
            throw new InvalidDataException("Manifest mismatch");
        var entrypoints = new List<string>();
        foreach (var name in Binaries)
        {
            var assembly = Module(name);
            if (assembly.GetName().Name != name || GetLoadContext(assembly) != this)
                throw new InvalidDataException($"Assembly not from package {name}");
            if (name is "GildedWake" or "GildedWake.Navigation")
            {
                foreach (var dependency in assembly.GetReferencedAssemblies())
                {
                    if (dependency.Name!.StartsWith("System.")) continue;
                    if (!Binaries.Contains(dependency.Name!) && dependency.Name is not ("Dalamud" or "Dalamud.Common" or
                        "FFXIVClientStructs" or "InteropGenerator.Runtime" or "Dalamud.Bindings.ImGui" or "Lumina.Excel" or
                        "Lumina" or "Newtonsoft.Json" or "Serilog"))
                        throw new InvalidDataException($"Unexpected reference {dependency}");
                    LoadFromAssemblyName(dependency);
                }
            }
            try
            {
                foreach (var type in assembly.GetTypes())
                {
                    if (!type.IsAbstract && type.GetInterfaces().Any(t =>
                        t.FullName is "Dalamud.Plugin.IAsyncDalamudPlugin" or "Dalamud.Plugin.IDalamudPlugin"))
                        entrypoints.Add($"{name}/{type.FullName}");
                }
            }
            catch (ReflectionTypeLoadException e)
            {
                throw new InvalidDataException($"{name}: " + string.Join(" | ",
                    e.LoaderExceptions.Select(x => x?.Message).Distinct().Take(5)));
            }
        }
        if (!entrypoints.SequenceEqual(["GildedWake/Saucy.Saucy"]))
            throw new InvalidDataException("Unexpected plugin entries: " + string.Join(", ", entrypoints));
        CheckGuide(plugin);
        Console.WriteLine($"Loaded {Binaries.Count} packed libraries, one API 15 plugin, version {plugin.GetName().Version}.");
        CheckCompression();
        return plugin;
    }

    private void CheckCompression()
    {
        using var encoder = (IDisposable)Activator.CreateInstance(Module("ZstdSharp").GetType("ZstdSharp.Compressor")!, [3])!;
        using var decoder = (IDisposable)Activator.CreateInstance(Module("ZstdSharp").GetType("ZstdSharp.Decompressor")!)!;
        byte[] sample = files["GildedWake.json"], packed = new byte[sample.Length * 2], raw = new byte[sample.Length];
        Type[] signature = [typeof(byte[]), typeof(byte[]), typeof(int)];
        var len = (int)encoder.GetType().GetMethod("Wrap", signature)!.Invoke(encoder, [sample, packed, 0])!;
        var decoded = (int)decoder.GetType().GetMethod("Unwrap", signature)!.Invoke(decoder, [packed[..len], raw, 0])!;
        if (decoded != sample.Length || !raw.AsSpan().SequenceEqual(sample))
            throw new InvalidDataException("Navigation compression failed");
    }

    internal void CheckMap(string? sqpack)
    {
        var nav = Module("GildedWake.Navigation");
        var type = nav.GetType("MappingTheRealm.WorldTravel.MappingNavigator", true)!;
        var arrivals = (IDictionary)type.GetMethod("ReadGroundArrivals", Members)!.Invoke(null, null)!;
        if (!arrivals.Contains(144u) || !arrivals.Contains(148u))
            throw new InvalidDataException("Missing Gold Saucer or Central Shroud arrivals");
        using var stream = nav.GetManifestResourceStream("walk-reachability.json")!;
        using var reachable = JsonDocument.Parse(stream);
        var zones = reachable.RootElement.EnumerateObject().Count();
        if (zones == 0) throw new InvalidDataException("Empty walk data");
        Console.WriteLine($"Navigation snapshot: {arrivals.Count} arrival zones, {zones} walk tables, Zstd round trip passed.");
        if (string.IsNullOrEmpty(sqpack) || sqpack == "-") return;

        int language = Convert.ToInt32(Enum.Parse(Module("Lumina").GetType("Lumina.Data.Language")!, "ChineseSimplified"));
        using var world = (IDisposable)Activator.CreateInstance(type, [Path.GetFullPath(sqpack), null, true, language, null])!;
        var areas = (IDictionary)type.GetMethod("GetTerritories", Members)!.Invoke(world, null)!;
        var npcs = (IDictionary)type.GetMethod("GetENpcs", Members)!.Invoke(world, null)!;
        string Place(uint id) => (string)type.GetMethod("GetTerritoryPlaceName", Members)!.Invoke(world, [id])!;
        if (!areas.Contains(144u) || !areas.Contains(148u) || !npcs.Contains(1010472u) || !Place(144).Contains("金碟"))
            throw new InvalidDataException($"Incomplete CN world data ({Place(144)}, {Place(148)})");
        Console.WriteLine($"CN client data: {areas.Count} territories, {npcs.Count} NPCs, {Place(144)}, {Place(148)}.");
    }

    public void Dispose() => Unload();
}
