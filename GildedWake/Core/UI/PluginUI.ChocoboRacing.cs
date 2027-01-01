using FFXIVClientStructs.FFXIV.Client.Game;
using Lumina.Excel.Sheets;
using Saucy.ChocoboBreeding;
using Saucy.ChocoboRacing;
using Saucy.Resources.Games;
using System;
using System.Collections.Generic;
using RaceChocoboManager = FFXIVClientStructs.FFXIV.Client.Game.RaceChocoboManager;

namespace Saucy;

public unsafe partial class PluginUI
{
    private static readonly ChocoboRaceRoulette[] RaceRoulettes =
    [
        ChocoboRaceRoulette.Random,
        ChocoboRaceRoulette.SagoliiRoad,
        ChocoboRaceRoulette.CostaDelSol,
        ChocoboRaceRoulette.TranquilPaths,
        ChocoboRaceRoulette.RandomNpc,
        ChocoboRaceRoulette.SagoliiRoadNpc,
        ChocoboRaceRoulette.CostaDelSolNpc,
        ChocoboRaceRoulette.TranquilPathsNpc,
    ];

    private static readonly (uint Id, bool Header)[] RaceItemLayout =
    [
        (0, true), (1, false), (2, false), (3, false), (4, false),
        (1, true), (5, false), (6, false), (7, false), (11, false),
        (2, true), (8, false), (9, false), (10, false),
    ];

    private static ChocoboRacingSettings RaceCfg => C.ChocoboRacing;

    private static string RaceText(string key) =>
        GamesStrings.ResourceManager.GetString("RacePanel" + key, GamesStrings.Culture) ?? key;

    private static string RouletteName(ChocoboRaceRoulette roulette)
    {
        var name = Svc.Data.GetExcelSheet<ContentRoulette>().GetRowOrDefault((uint)roulette)?.Name.ToString();
        if (string.IsNullOrWhiteSpace(name)) return roulette.ToString();
        var split = name.IndexOf('：');
        return split >= 0 && split + 1 < name.Length ? name[(split + 1)..] : name;
    }

    private string[]? _courses;
    private Pick TrackPicker()
    {
        _courses ??= Array.ConvertAll(RaceRoulettes, RouletteName);
        return Options(Array.IndexOf(RaceRoulettes, RaceCfg.Roulette), _courses, i => RaceCfg.Roulette = RaceRoulettes[i]);
    }

    private void DrawGuideRace()
    {
        RaceChocobo.RequestIfMissing();
        var bird = RaceChocobo.ReadAdult();
        var view = _view!;
        bool raising = BreedingRun.IsRunning || StableErrand.IsRunning || PermissionDiscard.IsRunning;
        bool gates = GoldSaucerGateRunner.Owns(ModuleNames.ChocoboRacing);
        bool running = ChocoboRacingSession.IsEnabled;
        if (!running && !raising && !gates)
        {
            var goal = RaceOptions.Goal(RaceCfg);
            int count = Math.Clamp(RaceCfg.RaceCount, 1, MaxCount);
            string target = goal switch
            {
                RaceGoal.Wins => $"赢得 {count} 场",
                RaceGoal.Rank40 => "练到 40 级",
                _ => $"跑够 {count} 场"
            };
            bool reached = goal == RaceGoal.Rank40 && bird?.Rank >= ChocoboBreedingPlan.RetireRank;
            string? blocked = RaceChocobo.IsLoaded && bird == null ? RaceText("NoBird") : reached ? RaceText("RankReached") : null;
            string? hint = RaceCfg.Roulette != ChocoboRacingSession.Track
                ? Loc.Format(RaceText("Rewarded"), RouletteName(ChocoboRacingSession.Track)) : null;
            view.RaceDesk(new(TrackPicker(), target,
                Options((int)goal, ["跑够指定场数", "赢得指定场数", "练到 40 级"], i => RaceOptions.SetGoal(RaceCfg, (RaceGoal)i)),
                goal == RaceGoal.Rank40 ? null : Limit(count, 1, MaxCount, n => RaceCfg.RaceCount = n),
                goal == RaceGoal.Wins ? RaceText("WinsHelp") : goal == RaceGoal.Rank40 ? RaceText("RankHelp") : null,
                blocked, hint, () => ChocoboRacingSession.SetEnabled(true)));
        }
        else
        {
            var rank = GoalRun.Leveling ? ChocoboBreedingPlan.MaxRank : ChocoboRacingSession.EffectiveRankGoal;
            int count = Math.Max(1, RaceCfg.RaceCount);
            var goal = gates ? RaceText("Gates") : rank > 0 ? Loc.Format(GamesStrings.RaceUntilRankX, rank)
                : Loc.Format(RaceText(RaceCfg.WinsOnly ? "WinsProgress" : "FinishesProgress"),
                    Math.Max(0, count - ChocoboRacingSession.RemainingRaces), count);
            if (raising && !gates) goal = $"{RaceText("Raising")} · {goal}";
            var seconds = ChocoboRacingSession.QueueDelaySeconds;
            var status = !running ? Loc.T(BreedingRun.IsRunning ? BreedingRun.Status : StableErrand.Status)
                : _guideReading?.Finished == true || ChocoboRacingSession.Settling ? RaceText("Settling")
                : seconds > 0 ? Loc.Format(RaceText("NextQueue"), seconds) : Loc.T(ChocoboRacingSession.Status);
            var summary = RouletteName(ChocoboRacingSession.Track);
            var manager = RaceChocoboManager.Instance();
            if (bird != null && manager != null)
            {
                var rating = manager->GetRating();
                var division = RaceClassName(rating, out var live);
                summary += $"  ·  {RaceText(live ? "ThisRace" : "NormalGroup")} {division}  ·  评分 {rating}";
            }
            if (raising && GoalRun.Leveling)
                summary += " · " + RaceText(GoalRun.TrainingOnly ? "TrainingOnly" : GoalRun.TrainingStats.Length > 0 ? "RaiseTraining" : "RaiseRace");
            var warning = ChocoboRaceDriver.IsPausedForManualInput
                ? Loc.Format(GamesStrings.ManualInputDetectedControlPausedX, ChocoboRaceDriver.ManualPauseSecondsLeft) : null;
            var owner = gates ? new Key("RaceRoute", "查看巡回安排", () => _stars.Requested = NavItem.GateRunner, true)
                : raising ? new Key("RaceOwner", "前往培养", () => _stars.Requested = NavItem.ChocoboBreeding, true)
                : new Key("StopRace", "停止比赛", () => ChocoboRacingSession.SetEnabled(false), Stop: true);
            view.RunningRace(new(status, summary, goal, warning, owner, _guideReading?.Place, _guideReading?.Stamina ?? 0));
        }
        DrawStarryPassport(view, bird);
        view.RaceOptionsPage(() => GuideTuning(bird));
    }

    private static RaceTuning GuideTuning(GoalPlanner.Adult? bird)
    {
        var cfg = RaceCfg;
        int min = Math.Clamp(cfg.PreferredLaneMin, 1, 8);
        int max = Math.Clamp(cfg.PreferredLaneMax, min, 8);
        const uint sprintId = ChocoboRaceDriver.SuperSprintAbility;
        var sprint = RaceOptions.Sprint(cfg, sprintId);
        bool separate = HasSuperSprint(bird);
        int total = 0, allowed = 0;
        foreach (var (id, header) in RaceItemLayout)
        {
            if (header) continue;
            ++total;
            if (!cfg.ExcludedItems.Contains(id)) ++allowed;
        }
        string help = RaceText(sprint switch
        {
            SprintChoice.Disabled => "SprintOffHelp",
            SprintChoice.Early => cfg.UsePredictiveDriver ? "EarlyHelp" : "EarlyBasicHelp",
            _ => cfg.UsePredictiveDriver ? "AutoHelp" : "AutoBasicHelp"
        });
        return new(Setting(cfg.UsePredictiveDriver, v => cfg.UsePredictiveDriver = v,
                RaceText(cfg.UsePredictiveDriver ? "PredictHelp" : "BasicHelp")),
            Setting(cfg.DynamicStaminaManagement, v => cfg.DynamicStaminaManagement = v,
                RaceText(cfg.DynamicStaminaManagement ? "AdaptiveHelp" : "FixedHelp")),
            Limit(cfg.FinalSprintPercent, 0, 100, v => cfg.FinalSprintPercent = v),
            Setting(!cfg.FreeLane, v => cfg.FreeLane = !v, RaceText("LaneHelp")),
            Limit(min, 1, max, v => cfg.PreferredLaneMin = v), Limit(max, min, 8, v => cfg.PreferredLaneMax = v),
            Setting(cfg.UseAbilities, v => cfg.UseAbilities = v, RaceText("SkillHelp")),
            separate ? Options((int)sprint, ["留到后程", "优先起跑", "不使用"],
                i => RaceOptions.SetSprint(cfg, sprintId, (SprintChoice)i), help) : null,
            () => SkillChoices(separate), ItemChoices, allowed, total,
            Limit(cfg.CooldownSeconds, 1, 60, v => cfg.CooldownSeconds = v),
            Options(cfg.PingCorrection, ["0 毫秒", "50 毫秒", "100 毫秒", "150 毫秒", "200 毫秒", "250 毫秒"],
                i => cfg.PingCorrection = i, RaceText("JumpHelp")),
            Setting(cfg.LearnRaceChoices, v => cfg.LearnRaceChoices = v, GamesStrings.LearnRaceChoicesHelp),
            Setting(cfg.RaceDiagnostics, v => cfg.RaceDiagnostics = v, GamesStrings.RecordRaceDiagnosticsHelp),
            C.ShowDebugUi ? Setting(cfg.ShowSteeringOverlay, v => cfg.ShowSteeringOverlay = v) : null,
            ChocoboRaceCofferTrial.LastLoadNote.Length > 0
                ? Loc.Format(GamesStrings.LearnedRacesAndSpotsXY, ChocoboRaceCofferTrial.Races, ChocoboRaceCofferTrial.SpotCount) : null,
            () => ChocoboRaceCofferTrial.Reset());
    }

    private static RaceChoice[] SkillChoices(bool separate)
    {
        var result = new List<RaceChoice>();
        foreach (var (name, ids, description) in abilityFamilies ??= BuildAbilityFamilies())
        {
            if (separate && ids.Contains(ChocoboRaceDriver.SuperSprintAbility)) continue;
            var excluded = RaceCfg.ExcludedAbilities;
            result.Add(new(name, Setting(!ids.Exists(excluded.Contains), on =>
            {
                excluded.RemoveAll(ids.Contains);
                if (!on) excluded.AddRange(ids);
            }, description)));
        }
        return result.ToArray();
    }

    private static RaceChoice[] ItemChoices()
    {
        var sheet = Svc.Data.GetExcelSheet<ChocoboRaceItem>();
        var result = new List<RaceChoice>();
        int group = 0;
        foreach (var (id, header) in RaceItemLayout)
        {
            if (header) { group = (int)id; continue; }
            var data = sheet.GetRowOrDefault(id);
            string name = data?.Name.ToString() is { Length: > 0 } n ? n : id.ToString();
            var excluded = RaceCfg.ExcludedItems;
            result.Add(new(name, Setting(!excluded.Contains(id), on =>
            {
                excluded.RemoveAll(x => x == id);
                if (!on) excluded.Add(id);
            }, data?.Description.ToString()), group));
        }
        return result.ToArray();
    }

    private static void DrawStarryPassport(StarryView view, GoalPlanner.Adult? bird)
    {
        var manager = RaceChocoboManager.Instance();
        if (bird == null || manager == null)
        {
            if (!RaceChocobo.IsLoaded) view.StatusLine(ChocoboDataMissingText);
            return;
        }
        var stats = ReadStarryAttributes(manager);
        var skills = $"{RaceChocobo.AbilityName(manager->AbilityHereditary)}  ·  {RaceChocobo.AbilityName(manager->AbilityLearned)}";
        view.Passport(new(DescribeBird(bird), bird.Stock.Pedigree, bird.Rank, manager->GetRating(), skills, stats));
    }

    private static BirdAttribute[] ReadStarryAttributes(RaceChocoboManager* manager)
    {
        RaceChocoboAttributeValues current, maximum, stars;
        manager->GetAttributesCurrent(&current);
        manager->GetAttributesMaximum(&maximum);
        manager->GetAttributesStars(&stars);
        var stats = new BirdAttribute[5];
        for (int i = 0; i < stats.Length; ++i)
            stats[i] = new(StatName(i), stars.Values[i] <= 3 ? StarText((int)stars.Values[i] + 1) : "—",
                (int)current.Values[i], (int)maximum.Values[i]);
        return stats;
    }

    private static bool HasSuperSprint(GoalPlanner.Adult? bird) => bird != null &&
        (bird.Stock.Ability == ChocoboRaceDriver.SuperSprintAbility || RaceChocobo.LearnedAbility == ChocoboRaceDriver.SuperSprintAbility);

    private static List<(string Name, List<uint> Ids, string Description)>? abilityFamilies;

    private static List<(string Name, List<uint> Ids, string Description)> BuildAbilityFamilies()
    {
        var families = new List<(string Name, List<uint> Ids, string Description)>();
        foreach (var row in Svc.Data.GetExcelSheet<ChocoboRaceAbility>())
        {
            var name = row.Name.ToString();
            if (name.Length == 0 || !ChocoboRaceTrack.IsActiveAbility(row.RowId))
            {
                continue;
            }

            if (families.Count > 0 && name.StartsWith(families[^1].Name, StringComparison.Ordinal))
            {
                families[^1].Ids.Add(row.RowId);
            }
            else
            {
                families.Add((name, [row.RowId], row.Description.ToString()));
            }
        }

        return families;
    }
}
