// SPDX-License-Identifier: AGPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.Json;

namespace Saucy.Quests;

internal record QuestChoice(string Type, string Prompt, string? Answer, bool Yes);

internal sealed record QuestStep
{
    public required string Do { get; init; }
    public uint Zone { get; init; }
    public uint Object { get; init; }
    public float[]? At { get; init; }
    public uint Destination { get; init; }
    public uint SideQuest { get; init; }
    public uint Item { get; init; }
    public string? Emote { get; init; }
    public bool Ground { get; init; }
    public bool SkipWithItem { get; init; }
    public float Wait { get; init; }
    public string[] Jobs { get; init; } = [];
    public uint[] SkipZones { get; init; } = [];
    public uint[] SkipQuests { get; init; } = [];
    public int[] Bits { get; init; } = [];
    public QuestChoice[] Choices { get; init; } = [];

    internal Vector3? Point => At is [var x, var y, var z] ? new(x, y, z) : null;
    internal bool IsIssuer => At == null && Do is "AcceptQuest" or "CompleteQuest";
    internal bool IsManual => Do is "Combat" or "Duty" or "SinglePlayerDuty" or "Craft" or "Gather"
        or "Fish" or "WaitForManualProgress" || SideQuest != 0;

    internal bool Done(ReadOnlySpan<byte> variables)
    {
        if (Bits.Length != 6 || variables.Length < 6) return false;
        var any = false;
        for (var i = 0; i < 6; i++)
        {
            if ((variables[i] & Bits[i]) != Bits[i]) return false;
            any |= Bits[i] != 0;
        }
        return any;
    }

    internal bool Skip(uint territory, byte job, Func<uint, bool> complete, Func<uint, bool> hasItem) =>
        Destination != 0 && territory == Destination || SkipZones.Contains(territory) ||
        SkipQuests.Length > 0 && SkipQuests.All(complete) ||
        Jobs.Length > 0 && !Jobs.Any(name => job == (name switch { "Miner" => 16, "Botanist" => 17, "Fisher" => 18, _ => -1 })) ||
        SkipWithItem && Item != 0 && hasItem(Item) || Do is "None" or "AttuneAetheryte" or "AttuneAethernetShard" or "UnlockTaxiStand";

    internal bool Matches(uint zone, uint objectId, Vector3 position) => Zone == zone && Object != 0 &&
        objectId == Object && Point is { } point && Vector3.DistanceSquared(point, position) <= 100;
}

internal sealed class QuestRoute
{
    public required Dictionary<int, QuestStep[]> Steps { get; init; }

    private static readonly Lazy<Dictionary<uint, QuestRoute>> Routes = new(() =>
    {
        using var stream = typeof(QuestRoute).Assembly.GetManifestResourceStream("GildedWake.Quests.json")
            ?? throw new InvalidDataException("缺少金碟任务路线。");
        return Read(stream);
    });

    internal static Dictionary<uint, QuestRoute> Read(Stream input) =>
        JsonSerializer.Deserialize<Dictionary<uint, QuestRoute>>(input) ?? throw new InvalidDataException("任务路线为空。");

    internal static uint Row(uint id) => (id is > 0 and < 65536) ? id + 65536 : id;
    internal static QuestRoute? For(uint id) => Row(id) is > 65536 and < 131072 ? Routes.Value.GetValueOrDefault(id & 65535) : null;
}
