using Lumina.Excel.Sheets;
using Saucy.ChocoboBreeding;
using Saucy.ChocoboRacing;
using Saucy.Resources.Games;
using System.Collections.Generic;
using System.Linq;

namespace Saucy;

public unsafe partial class PluginUI
{
    private static string ChocoboDataMissingText =>
        RaceChocobo.CanRequest ? GamesStrings.ReadingYourChocobo : GamesStrings.YourChocoboCannotBeReadDuringADuty;

    private static Registration ReadRegistration()
    {
        var first = RaceCfg.NameFirstWord;
        var last = RaceCfg.NameSecondWord;
        return new(first, last, first == 0 ? "" : NamingWindow.WordText(first), last == 0 ? "" : NamingWindow.WordText(last),
            () => NamingWindow.Words, (prefix, id) => EditGoal(() =>
            {
                if (prefix)
                {
                    RaceCfg.NameFirstWord = id;
                    if (id == 0) RaceCfg.NameSecondWord = 0;
                }
                else if (RaceCfg.NameFirstWord != 0) RaceCfg.NameSecondWord = id;
            }));
    }

    private static Feathers ReadFeathers(byte choice, GoalPlanner.Adult? own, IReadOnlyList<BreedingForm> forms)
    {
        var dye = RaceChocobo.FeatherColours.FirstOrDefault(row => row.RowId == choice);
        Plumage[] Read() => [..RaceChocobo.FeatherColours.Select(row=>new Plumage((byte)row.RowId,
            RaceChocobo.FeatherName(row),row.Color&0xffffffu,own?.Stock.Colour==row.RowId ||
            forms.Any(f=>f.Colour==row.RowId && (f.Kind==FormKind.Fledgling || GoalPlanner.CanBreed(f)))))];
        return new(choice, choice == 0 ? "不限羽色" : ColourLabel(choice), dye.RowId == 0 ? null : dye.Color & 0xffffffu, Read,
            id => EditGoal(() => RaceCfg.GoalColour = id));
    }

    private static Documents ReadDocuments(IReadOnlyList<BreedingForm> forms, BreedingStep? pair)
    {
        bool chosen(BreedingForm form, BreedingForm? other) => other != null && other.SlotKey == form.SlotKey && GoalPlanner.Same(other, form);
        Certificate Row(BreedingForm form)
        {
            var label = BagLabel(form);
            if (form.Kind == FormKind.Proof) return new(label + "　" + RaceChocobo.ItemName(form.ItemId), null, null,
                RaceChocobo.FormatDate(form.ReadyAt), "", "", "", false);
            var dye = RaceChocobo.FeatherColours.FirstOrDefault(row => row.RowId == form.Colour);
            var selected = chosen(form, pair?.Selected) || chosen(form, pair?.Partner);
            string status = form.Kind == FormKind.Fledgling ? "雏鸟" : $"{(form.Kind == FormKind.Permission ? "配种许可" : "退役证明")}　余 {form.Capacity} 次";
            return new(label + "　" + (form.Female ? "母" : "公") + "鸟 G" + form.Pedigree, ColourLabel(form.Colour),
                dye.RowId == 0 ? null : dye.Color & 0xffffffu, status,
                form.SireStars is { Length: >= 5 } sire ? "父系　" + string.Join("　", sire) : "",
                form.DamStars is { Length: >= 5 } dam ? "母系　" + string.Join("　", dam) : "",
                StockLabel(form) + "　" + RaceChocobo.ItemName(form.ItemId) + "\n" + StockGenes(form), selected);
        }
        return new(forms.Count, () => [.. forms.Select(Row)], BreedingRun.CanDiscardOldForms ? () =>
        {
            if (BreedingRun.CanDiscardOldForms) BreedingRun.DiscardOldForms();
        }
        : null, GamesStrings.DiscardOldFormsNowHelp);
    }

    private static Errand? SingleStep(bool skillFilter)
    {
        if (!RaceChocobo.AreBagsLoaded || BreedingRun.IsRunning || StableErrand.IsRunning ||
            ChocoboBreedingPlan.SingleAction(RaceChocobo.GetSteps()) is not { } step) return null;
        if (step.Kind == BreedingStepKind.UnlockCovering)
            return new(null, RaceChocobo.UnlockCoveringText, new("UnlockCovering", "引导完成配种解锁任务",
                ParkQuest.IsRunning ? null : () => RaceChocobo.TryStartCoveringQuest()));
        // The legacy one-off command does not retain the reviewed pairing.
        if (skillFilter) return null;

        Flag? retire = step.Kind == BreedingStepKind.Retire ?
            new(RaceCfg.RetireAutomatically, on => EditGoal(() => RaceCfg.RetireAutomatically = on), GamesStrings.AnswerTheRetiringQuestionsForMeHelp)
            : null;
        Key? button = null;
        if (StableErrand.TryGetCost(step, out int cost))
        {
            var label = retire is { On: false } ? GamesStrings.TakeMeToTheTrainer : cost == 0 ? GamesStrings.DoThisForMe :
                Loc.Format(StableErrand.IsPaidInGil(step) ? GamesStrings.DoThisForMeXGil : GamesStrings.DoThisForMeXMGP, cost.ToString("N0"));
            bool enabled = StableErrand.CanStart && StableErrand.CanAfford(step, cost);
            button = new("SingleErrand", label, enabled ? () => StableErrand.Start(step) : null);
        }
        return new(retire, RaceChocobo.Describe(step), button);
    }

    private static string StatName(int index) => Svc.Data.GetExcelSheet<RacingChocoboParam>().GetRow((uint)index).Name.ToString();

    private static string StarText(int stars) => new string('★', stars) + new string('☆', 4 - stars);

    private static string? RaceClassName(int rating, out bool live)
    {
        var group = ChocoboRaceCourse.DisplayDivision(rating);
        live = group.RaceId != 0;
        return group.RankId != 0 && Svc.Data.GetExcelSheet<ChocoboRaceRank>().GetRowOrDefault(group.RankId) is { } row &&
            row.Name.RowId != 0 ? row.Name.Value.Text.ToString() : null;
    }
}
