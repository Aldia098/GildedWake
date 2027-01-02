using ECommons.UIHelpers.AddonMasterImplementations;
using FFXIVClientStructs.FFXIV.Client.UI;
using Lumina.Excel;
using Saucy.Framework;

namespace Saucy.ChocoboBreeding;

internal static unsafe class RetireDialogue
{
    private const string TextSheet = "custom/002/CmnGscChocoboRaceRetire_00232";
    private const uint RetireQuestion = 1;
    private const uint PlainFarewell = 7;
    private const uint PraisingFarewell = 8;

    public static bool IsAskingToRetire(string question) => Matches(question, RetireQuestion);

    public static bool TrySayFarewell(AddonSelectString* menu)
    {
        var plain = -1;
        var praise = -1;
        var filtered = GoalRun.Active && (GoalRun.Target.SkillFilter || GoalRun.Current?.Promoting == true);
        var own = filtered ? RaceChocobo.ReadAdult() : null;
        // An active skill plan requires the exact named praise option, not
        // whichever entry with the shared prefix happens to come last.
        byte wanted = own == null ? (byte)0 : own.Certificate(GoalRun.Target).Ability;
        var entries = new AddonMaster.SelectString(menu).Entries;
        for (var i = 0; i < entries.Length; i++)
        {
            if (Matches(entries[i].Text, PraisingFarewell))
            {
                if (wanted == 0 || TrainerAbility.Named(entries[i].Text, RaceChocobo.Abilities) == wanted)
                    praise = i;
            }
            else if (Matches(entries[i].Text, PlainFarewell))
            {
                plain = i;
            }
        }

        if (filtered && own == null) return false;
        if (wanted != 0) return praise >= 0 && SelectStringHelper.TrySelectEntry(menu, praise);

        // Any learned ability replaces the plain farewell with the praising one, so it can be the only way to retire.
        var pick = GoalRun.Active
            ? (RaceChocobo.LearnedAbility == 58 || plain < 0 ? praise : plain)
            : (RaceChocobo.HasLearnedDressage || plain < 0 ? praise : plain);
        return pick >= 0 && SelectStringHelper.TrySelectEntry(menu, pick);
    }

    private static bool Matches(string text, uint row) =>
        SelectYesnoHelper.MatchesText(text, Svc.Data.GetExcelSheet<RawRow>(name: TextSheet).GetRow(row).ReadStringColumn(1));
}
