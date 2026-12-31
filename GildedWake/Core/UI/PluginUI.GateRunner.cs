using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Components;
using Dalamud.Interface.Utility.Raii;
using Saucy.Resources.Dependencies;
using Saucy.Resources.Games;
using Saucy.Resources.Triad;
using System;
using System.Collections.Generic;
namespace Saucy;

public unsafe partial class PluginUI
{
    private void DrawGateRunnerPanel()
    {
        SaucyTheme.DrawSection(GamesStrings.Options, null, DrawGateRunnerPanelBody);
    }

    private static void DrawGateChoice(string label, string name)
    {
        bool selected = GoldSaucerGateRunner.OnItinerary(name);
        if (!Widgets.CheckRow(label, ref selected)) return;
        GoldSaucerGateRunner.SetItinerary(name, selected);
        C.Save();
    }

    private void DrawGateRunnerPanelBody()
    {
        if (Resources.Localization.Current.TwoLetterISOLanguageName == "zh")
            ImGui.TextWrapped("巡回只参加这里勾选的活动。自己进场时，按各玩法的开关执行。");
        else ImGui.TextWrapped(GamesStrings.CyclesThroughEnabledGATEsAirForceOneSliceIsRightAndAnyWayThe);
        DrawGateChoice("巡回时参加空军装甲驾驶员", ModuleNames.AirForceOne);
        DrawGateChoice("巡回时参加快刀斩魔", ModuleNames.SliceIsRight);
        DrawGateChoice("巡回时参加喷风中的幸存者", ModuleNames.AnyWayTheWindBlows);
        DrawLeapChoice("巡回时参加虚景跳跳乐大挑战");
        DrawRescueChoice("巡回时参加小雏鸟的营救者");

        DrawBetweenGatesList();
        DrawTourExtras();
        ImGui.TextDisabled(GoldSaucerGateRunner.Status);
    }

    private static void DrawTourExtras()
    {
        var bellTrips = C.GoldSaucerGates.RetainerBellTrips;
        if (Widgets.SwitchRow(GamesStrings.VisitASummoningBellBetweenGATEsWhenRetainersAreReady, ref bellTrips, GamesStrings.BellTripHelp))
        {
            C.GoldSaucerGates.RetainerBellTrips = bellTrips;
            C.Save();
        }

        var sellSpare = C.SellSpareTriadCards;
        if (Widgets.SwitchRow(TriadStrings.OpenCardPacksAndSellSpareCards, ref sellSpare, TriadStrings.OpenCardPacksAndSellSpareCardsHelp))
        {
            C.SellSpareTriadCards = sellSpare;
            C.Save();
        }

        var joinTournaments = C.GoldSaucerGates.JoinOpenTournaments;
        if (Widgets.SwitchRow(GamesStrings.JoinOpenTournaments, ref joinTournaments, GamesStrings.JoinOpenTournamentsHelp))
        {
            C.GoldSaucerGates.JoinOpenTournaments = joinTournaments;
            C.Save();
        }

        var useVipCards = C.GoldSaucerGates.UseVipCards;
        if (Widgets.SwitchRow(GamesStrings.UseVipCards, ref useVipCards, GamesStrings.UseVipCardsHelp))
        {
            C.GoldSaucerGates.UseVipCards = useVipCards;
            C.Save();
        }

        if (GoldSaucerGateRunner.IsRunning)
        {
            var stopAfter = GoldSaucerGateRunner.StopAfterCurrent;
            if (Widgets.CheckRow(GamesStrings.StopAfterCurrentTask, ref stopAfter, GamesStrings.StopAfterCurrentTaskHelp))
            {
                GoldSaucerGateRunner.StopAfterCurrent = stopAfter;
            }
        }
    }

    private void DrawStarryTour()
    {
        var plan = C.GoldSaucerGates;
        var entries = plan.BetweenGatesGames;
        var guide = _view!;
        guide.TourBill = PrintTourBill();
        bool running = StarEnabled(NavItem.GateRunner);
        bool IsOn(NavItem item) => item switch
        {
            NavItem.LeapOfFaith => plan.LeapOnTour,
            NavItem.Cliffhanger => plan.RescueOnTour,
            _ => ArrivalKey(item) is { } gate && GoldSaucerGateRunner.OnItinerary(gate)
        };
        void Set(NavItem item, bool value)
        {
            if (item == NavItem.LeapOfFaith) plan.LeapOnTour = value;
            else if (item == NavItem.Cliffhanger) plan.RescueOnTour = value;
            else if (ArrivalKey(item) is { } gate) GoldSaucerGateRunner.SetItinerary(gate, value);
            C.Save();
        }
        guide.Tour(running, RaceCfg.GatesWhileWaiting, IsOn, Set, value =>
        {
            RaceCfg.GatesWhileWaiting = value;
            C.Save();
        }, DrawTourExtras, running ? GoldSaucerGateRunner.Status : null);

        FillerRow Row(int index)
        {
            var entry = entries[index];
            var key = RibbonFromFiller(entry.Game);
            string label = key.HasValue ? StarNavigation.Find(key.Value).Label : BetweenGatesList.GetName(entry.Game);
            string count = entry.Goal <= 0 ? "不限次数" : $"{entry.Goal} 次";
            string note = entry.Game switch
            {
                BetweenGatesActivity.ChocoboBreeding => "按赛鸟培养设置执行",
                BetweenGatesActivity.ChocoboRacing when entry.RankGoal > 0 => $"{count}  ·  到 {entry.RankGoal} 级停止",
                BetweenGatesActivity.MiniCactpot => "每日刮奖",
                BetweenGatesActivity.JumboCactpot => "每周选号",
                BetweenGatesActivity.TripleTriad =>
                    $"{GetTriadNpcName(BetweenGatesList.FindTriadNpc(entry)) ?? GamesStrings.ChooseAnOpponent}  ·  " +
                    (entry.UntilAllCards ? "集齐卡牌" : count),
                _ => count
            };
            if (GoldSaucerGateRunner.IsRunning && BetweenGatesList.Describe(entry) is { Length: > 0 } state)
                note += "  ·  " + state;
            return new(key, label, note);
        }
        void Add()
        {
            foreach (var game in Enum.GetValues<BetweenGatesActivity>())
            {
                if (game == BetweenGatesActivity.Idle) continue;
                var key = RibbonFromFiller(game);
                var title = key.HasValue ? StarNavigation.Find(key.Value).Label : BetweenGatesList.GetName(game);
                if (!ImGui.Selectable($"{title}###GuideAdd{game}")) continue;
                entries.Add(new() { Game = game });
                C.Save();
            }
        }
        var (index, action) = guide.Fillers(entries.Count, Row, Add, i => EditFiller(entries[i]));
        switch (action)
        {
            case FillerAction.Remove:
                entries.RemoveAt(index);
                break;
            case FillerAction.Up:
            case FillerAction.Down:
                int target = index + (action == FillerAction.Up ? -1 : 1);
                (entries[index], entries[target]) = (entries[target], entries[index]);
                break;
            default: return;
        }
        C.Save();
    }

    private void EditFiller(BetweenGatesEntry entry)
    {
        ImGui.TextUnformatted(BetweenGatesList.GetName(entry.Game));
        var hint = FillerHelp(entry);
        if (hint != null) SaucyTheme.TextDisabledWrapped(hint);
        if (!BetweenGatesList.IsCactpot(entry) && entry.Game != BetweenGatesActivity.ChocoboBreeding)
        {
            bool changed = entry.Game == BetweenGatesActivity.TripleTriad && DrawTriadOpponent(entry);
            int count = entry.Goal;
            if (Widgets.NumberRow("次数（0 不限）", ref count, 0, 9999))
            {
                entry.Goal = count;
                changed = true;
            }
            int rank = entry.RankGoal;
            if (entry.Game == BetweenGatesActivity.ChocoboRacing &&
                Widgets.NumberRow("停止等级（0 关闭）", ref rank, 0, ChocoboBreeding.ChocoboBreedingPlan.MaxRank))
            {
                entry.RankGoal = rank;
                changed = true;
            }
            if (changed) C.Save();
        }
        if (RibbonFromFiller(entry.Game) is { } item && ImGui.Button("打开玩法设置"))
        {
            OpenPage(item);
            ImGui.CloseCurrentPopup();
        }
        ImGui.SameLine();
        if (ImGui.Button("完成")) ImGui.CloseCurrentPopup();
    }

    private static void DrawBetweenGatesList()
    {
        ImGui.Spacing();
        ImGui.TextUnformatted(GamesStrings.GamesBetweenGATEs);
        Widgets.HelpMarker(GamesStrings.GamesBetweenGATEsHelp);

        var entries = C.GoldSaucerGates.BetweenGatesGames;
        if (entries.Count == 0)
        {
            ImGui.TextDisabled(GamesStrings.NoGamesSaucyWaitsBetweenGATEs);
        }

        for (var i = 0; i < entries.Count; i++)
        {
            ImGui.PushID(i);
            var changed = DrawBetweenGatesEntry(entries, i);
            ImGui.PopID();
            if (changed)
            {
                C.Save();
                break;
            }
        }

        ImGui.SetNextItemWidth(220 * ImGuiHelpers.GlobalScale);
        if (ImGui.BeginCombo("###SaucyGateRunnerAdd", GamesStrings.AddAGame))
        {
            foreach (var game in Enum.GetValues<BetweenGatesActivity>())
            {
                if (game != BetweenGatesActivity.Idle && ImGui.Selectable($"{BetweenGatesList.GetName(game)}###SaucyGateRunnerAdd{game}"))
                {
                    entries.Add(new() { Game = game });
                    C.Save();
                }
            }

            ImGui.EndCombo();
        }

        ImGui.Spacing();
    }

    private static string? FillerHelp(BetweenGatesEntry entry) => entry.Game switch
    {
        BetweenGatesActivity.ChocoboRacing => GamesStrings.ChocoboRacingBetweenGATEsHelp,
        BetweenGatesActivity.ChocoboBreeding => GamesStrings.ChocoboBreedingBetweenGATEsHelp,
        BetweenGatesActivity.Mahjong => GamesStrings.DomanMahjongBetweenGATEsHelp,
        BetweenGatesActivity.MiniCactpot => GamesStrings.MiniCactpotBetweenGATEsHelp,
        BetweenGatesActivity.JumboCactpot => GamesStrings.JumboCactpotBetweenGATEsHelp,
        _ => null
    };

    private static bool DrawBetweenGatesEntry(List<BetweenGatesEntry> entries, int index)
    {
        var entry = entries[index];
        using (ImRaii.Disabled(index == 0))
        {
            if (ImGuiComponents.IconButton("Up", FontAwesomeIcon.ArrowUp))
            {
                (entries[index - 1], entries[index]) = (entry, entries[index - 1]);
                return true;
            }
        }

        ImGui.SameLine();
        using (ImRaii.Disabled(index == entries.Count - 1))
        {
            if (ImGuiComponents.IconButton("Down", FontAwesomeIcon.ArrowDown))
            {
                (entries[index + 1], entries[index]) = (entry, entries[index + 1]);
                return true;
            }
        }

        ImGui.SameLine();
        if (ImGuiComponents.IconButton("Remove", FontAwesomeIcon.Trash))
        {
            entries.RemoveAt(index);
            return true;
        }

        ImGui.SameLine();
        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted($"{index + 1}. {BetweenGatesList.GetName(entry.Game)}");
        var help = FillerHelp(entry);
        if (help != null)
        {
            Widgets.HelpMarker(help);
        }

        if (GoldSaucerGateRunner.IsRunning)
        {
            ImGui.SameLine();
            ImGui.PushTextWrapPos(0f);
            ImGui.TextDisabled(BetweenGatesList.Describe(entry));
            ImGui.PopTextWrapPos();
        }

        if (BetweenGatesList.IsCactpot(entry) || entry.Game == BetweenGatesActivity.ChocoboBreeding)
        {
            return false;
        }

        ImGui.Indent();
        var changed = entry.Game == BetweenGatesActivity.TripleTriad && DrawTriadOpponent(entry);
        changed |= DrawGoal(GamesStrings.GoalZeroMeansNoLimit, entry.Goal, 9999, value => entry.Goal = value);
        if (entry.Game == BetweenGatesActivity.ChocoboRacing)
        {
            ImGui.SameLine();
            changed |= DrawGoal(GamesStrings.StopAtRankZeroMeansOff, entry.RankGoal, ChocoboBreeding.ChocoboBreedingPlan.MaxRank, value => entry.RankGoal = value);
        }

        ImGui.Unindent();
        return changed;
    }

    private static bool DrawGoal(string label, int value, int max, Action<int> set)
    {
        ImGui.SetNextItemWidth(GoldSaucerRunSettingsUi.CompactCountInputWidth * ImGuiHelpers.GlobalScale);
        if (!ImGui.InputInt(label, ref value))
        {
            return false;
        }

        set(Math.Clamp(value, 0, max));
        return true;
    }

    private static bool DrawTriadOpponent(BetweenGatesEntry entry)
    {
        var changed = false;
        var chosen = BetweenGatesList.FindTriadNpc(entry);
        ImGui.SetNextItemWidth(260 * ImGuiHelpers.GlobalScale);
        if (ImGui.BeginCombo("###Opponent", GetTriadNpcName(chosen) ?? GamesStrings.ChooseAnOpponent))
        {
            foreach (var npc in BetweenGatesList.GetTriadNpcs())
            {
                if (ImGui.Selectable($"{GetTriadNpcName(npc)}###{npc.triadId}", npc == chosen))
                {
                    entry.TriadId = npc.triadId;
                    changed = true;
                }
            }

            ImGui.EndCombo();
        }

        var untilAllCards = entry.UntilAllCards;
        if (Widgets.CheckRow(GamesStrings.UntilIOwnAllOfTheirCards, ref untilAllCards))
        {
            entry.UntilAllCards = untilAllCards;
            changed = true;
        }

        return changed;
    }

    private static string? GetTriadNpcName(GameNpcInfo? npc) =>
        npc == null ? null : TriadNpcDB.Get().FindByID(npc.npcId)?.Name;
}
