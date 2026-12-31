using Lumina;
using Lumina.Data;
using Lumina.Excel.Sheets;
using Saucy.Mahjong;
using System.Text.Json;

// Read only the static lookup tables used by the preview. No player or inventory data.
using var data = new GameData(args[0], new LuminaOptions
{
    DefaultExcelLanguage = Language.ChineseSimplified, LoadMultithreaded = false
});
if (args is [_, "--verify-package", var package])
{
    CnPackageData.Validate(data, package);
    return;
}
var courses = data.GetExcelSheet<ContentFinderCondition>()!
    .Where(x => x.TerritoryType.RowId is 389 or 390 or 391)
    .GroupBy(x => x.TerritoryType.RowId).Select(g => new { territory=g.Key, course=g.Select(x=>x.Name.ToString()).First(x=>x.Contains("陆行鸟竞赛：")).Split('：')[1], place=g.First().TerritoryType.Value.Bg.ToString() }).ToArray();
foreach (var race in courses) Console.WriteLine($"Course {race.territory} = {race.course} ({race.place})");
if (courses.Length != 3 || courses.Single(x=>x.territory==389).course != "太阳海岸" ||
    courses.Single(x=>x.territory==390).course != "荒野大道" || courses.Single(x=>x.territory==391).course != "恬静小路")
    throw new InvalidDataException("The native course artwork map is out of date.");
var ranks = data.GetExcelSheet<ChocoboRaceRank>()!
    .Where(x => x.Name.RowId != 0 && x.RatingMin > 0)
    .Select(x => new { min = x.RatingMin, max = x.RatingMax, label = x.Name.Value.Text.ToString() })
    .OrderBy(x => x.min).ToArray();
foreach (var i in Enumerable.Range(1, 300))
    _ = ranks.Single(x => x.min <= i && i <= x.max);
var tables = new[] { MahjongSources.NoviceTable, MahjongSources.IntermediateTable, MahjongSources.AdvancedTable }
    .Select(id => data.GetExcelSheet<EObjName>()!.GetRow(id).Singular.ToString())
    .Concat(data.GetExcelSheet<ContentFinderCondition>()!.Where(x => x.TerritoryType.RowId == MahjongSources.DutyTerritory)
        .Select(x => x.Name.ToString()).Where(x => x.Length > 0))
    .Distinct().ToArray();
var triad = data.GetExcelSheet<TripleTriad>()!.Select(x=>x.RowId).Where(x=>x>0).ToHashSet();
var residents = data.GetExcelSheet<ENpcResident>()!;
var characters = data.GetExcelSheet<Level>()!.Where(x => x.Type == 8 && x.Territory.RowId is 144 or 388)
    .Select(x => x.Object.RowId).ToHashSet();
var opponents = data.GetExcelSheet<ENpcBase>()!
    .Where(x => characters.Contains(x.RowId) && x.ENpcData.FirstOrDefault(n=>triad.Contains(n.RowId)).RowId > 0)
    .Select(x=>residents.GetRowOrDefault(x.RowId)?.Singular.ToString())
    .Where(x=>!string.IsNullOrWhiteSpace(x)).Distinct().ToArray();
var skills = new List<string>();
foreach (var item in data.GetExcelSheet<ChocoboRaceAbility>()!)
{
    var name = item.Name.ToString();
    if (name.Length == 0 || item.ChocoboRaceAbilityType.ValueNullable?.IsActive != true) continue;
    if (skills.Count == 0 || !name.StartsWith(skills[^1], StringComparison.Ordinal)) skills.Add(name);
}
uint[] ids = [1,2,3,4,5,6,7,11,8,9,10];
var items = ids.Select(id => data.GetExcelSheet<ChocoboRaceItem>()!.GetRow(id).Name.ToString()).ToArray();
Console.WriteLine($"All 300 ratings matched a single division. {ranks.Length} rows, {tables.Length} tables or duties, {opponents.Length} opponents.");
File.WriteAllText(args[1], JsonSerializer.Serialize(new {ranks,tables,opponents,skills,items,courses}));
