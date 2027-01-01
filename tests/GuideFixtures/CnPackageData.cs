// SPDX-License-Identifier: AGPL-3.0-or-later
using Lumina;
using Lumina.Excel.Sheets;
using Saucy.Quests;
using System.IO.Compression;
using System.Reflection;

internal static class CnPackageData
{
    // Static tables only. Checks the selected client version against the actual archive.
    public static void Validate(GameData data, string file)
    {
        using var zip = ZipFile.OpenRead(file);
        using var binary = new MemoryStream();
        using (var input = zip.GetEntry("GildedWake.dll")!.Open()) input.CopyTo(binary);
        var plugin = Assembly.Load(binary.ToArray());
        var courses = data.GetExcelSheet<ContentFinderCondition>()!
            .Where(row => row.Name.ToString() == "虚景跳跳乐大挑战").ToArray();
        var nav = plugin.GetManifestResourceNames().Where(name => name.StartsWith("Saucy.Leap.") && name.EndsWith(".nav")).ToHashSet();
        if (courses.Length != 27 || !nav.SetEquals(courses.Select(row => $"Saucy.Leap.leap{row.RowId}.nav")) ||
            !courses.Select(row => row.TerritoryType.RowId).ToHashSet().SetEquals([792u, 899u, 1098u]))
            throw new InvalidDataException("CN Leap of Faith name or course set changed");
        Console.WriteLine($"CN jump course title and all {courses.Length} packaged routes match.");

        using var stream = plugin.GetManifestResourceStream("GildedWake.Quests.json")!;
        var pack = QuestRoute.Read(stream);
        var expected = data.GetExcelSheet<TripleTriad>()!.SelectMany(row => row.PreviousQuest.Select(quest => quest.RowId))
            .Where(id => id != 0).Select(id => id & 65535).Append(576u).ToHashSet();
        if (!expected.SetEquals(pack.Keys)) throw new InvalidDataException("CN quest set changed");
        var quests = data.GetExcelSheet<Quest>()!;
        var territories = data.GetExcelSheet<TerritoryType>()!;
        int verified = 0;
        foreach (var (number, route) in pack)
        {
            var quest = quests.GetRow(QuestRoute.Row(number));
            var end = route.Steps[255].Last();
            if (quest.IssuerLocation.ValueNullable == null || quest.IssuerStart.RowId == 0 || quest.Name.IsEmpty ||
                (end.IsIssuer ? quest.IssuerStart.RowId : end.Object) != quest.TargetEnd.RowId)
                throw new InvalidDataException($"Quest endpoints changed: {number}");
            var steps = route.Steps.Values.SelectMany(x => x).ToArray();
            foreach (var step in steps.Where(x => x.Zone != 0))
                if (!territories.HasRow(step.Zone)) throw new InvalidDataException($"Missing zone {number}/{step.Zone}");
            var keys = steps.SelectMany(x => x.Choices).SelectMany(c => new[] { c.Prompt, c.Answer })
                .Where(k => !string.IsNullOrWhiteSpace(k)).Distinct().ToArray();
            if (keys.Length == 0) continue;
            var name = QuestText.SheetName(quest.Id.ToString()) ?? throw new InvalidDataException($"No quest sheet {number}");
            var labels = data.GetExcelSheet<QuestText>(name: name)!.Where(row => !row.Value.IsEmpty)
                .Select(row => row.Key.ToString()).ToHashSet();
            foreach (var key in keys)
                if (!labels.Contains(key!)) throw new InvalidDataException($"Missing text {number}/{key}");
            verified += keys.Length;
        }

        var menus = data.GetExcelSheet<Addon>()!;
        if (!menus.GetRow(2385).Text.ToString().Contains("查看雇员探险情况") ||
            !menus.GetRow(2383).Text.ToString().Contains("让雇员返回") ||
            data.GetExcelSheet<Item>()!.GetRow(21072).Name.ToString() != "探险币" ||
            !data.GetExcelSheet<RetainerTask>()!.Any(task => task.VentureCost > 0))
            throw new InvalidDataException("Unexpected CN retainer options");
        foreach (var (id, text) in new (uint, string)[] { (19, "下跪"), (34, "鼓励"), (49, "大失所望"), (105, "抚摸") })
            if (data.GetExcelSheet<Emote>()!.GetRow(id).Name.ToString() != text)
                throw new InvalidDataException($"Emote {id} changed");
        Console.WriteLine($"Verified {expected.Count} CN quests, {verified} dialogue keys, four emotes and retainer menus/venture currency.");
    }
}
