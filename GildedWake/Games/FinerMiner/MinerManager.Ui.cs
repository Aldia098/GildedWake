using Dalamud.Bindings.ImGui;
using ECommons.Automation.UIInput;
using ECommons.ImGuiMethods;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Saucy.Framework;
using Saucy.Resources.Games;
using System;
using System.Linq;
using static ECommons.GenericHelpers;
namespace Saucy.FinerMiner;

public unsafe partial class MinerManager
{
    public void SetEnabled(bool enabled)
    {
        if (enabled && !IsAnyMinerMachineInRange())
        {
            DuoLog.Warning(GamesStrings.NoFinerMinerMachineNearbyMoveCloserToTheMachine);
            return;
        }

        RoundsWonThisGame = 0;
        ToggleModule(enabled);
        C.Save();
    }

    internal bool Bank { get => Exit; set => Exit = value; }

    public void DrawDebug()
    {
        {
            if (TryGetAddonByName<AtkUnitBase>("MiniGameAimg", out var addon) && IsAddonReady(addon))
            {
                if (IsInTargetZone(addon))
                {
                    ImGuiEx.Text("Cursor in target zone");
                }
            }
        }
        {
            if (TryGetAddonByName<AtkUnitBase>(FinerMinerInfo.AddonName, out var addon) && IsAddonReady(addon))
            {
                var button = addon->GetComponentButtonById(FinerMinerInfo.NodeIds.SwingButton);
                var cursor = GetCursor();
                ImGuiEx.Text($"Cursor: {cursor}");
                ImGui.Checkbox("Only request", ref OnlyRequest);
                ImGui.SetNextItemWidth(100f);
                ImGui.InputInt("Request input", ref RequestInput);
                ImGui.SameLine();
                if (ImGui.Button("Request"))
                {
                    Request = RequestInput;
                }

                ImGui.SameLine();
                if (ImGui.Button("Reset"))
                {
                    Request = null;
                }

                ImGuiEx.Text($"Button enabled: {button->IsEnabled}");
                {
                    var na = AtkStage.Instance()->GetNumberArrayData(NumberArrayType.GoldSaucerArcadeMachine);
                    if (na != null)
                    {
                        var parts = new string[8];
                        for (var i = 0; i < 8; i++)
                        {
                            parts[i] = $"[{i}]={na->IntArray[i]}";
                        }
                        ImGuiEx.Text($"NumberArray.GoldSaucerArcadeMachine: {string.Join(", ", parts)}");
                    }
                }
                ImGuiEx.Text($"Health: {GetHealth(addon)}");
                ImGuiEx.Text($"Hit pending: {GetHitPending(addon)}");
                ImGuiEx.Text($"Pending: {PendingCursor}, previous health: {PreviousHealth}");
                if (ImGui.Button("Click"))
                {
                    if (button->IsEnabled)
                    {
                        PendingCursor = cursor;
                        PreviousHealth = GetHealth(addon);
                        button->ClickAddonButton(addon);
                    }
                }

                ImGuiEx.Text($"Next: {Next}, miss radius: {MissRadius:F1}");
                ImGuiEx.Text($"Positions left: {GetCandidates(MissRadius).Count(x => x)}");
                ImGuiEx.Text($"Results:\n{Results.Select(x => $"{x.Position}={x.Power}").Print("\n")}");
            }
        }
        {
            if (SelectStringHelper.TryGetArcadeMenu(out var startMenu))
            {
                var entryCount = SelectStringHelper.TryGetArcadeMenuEntryCount(startMenu, out var count) ? count : -1;
                ImGuiEx.Text(
                    $"SelectString arcade yes/no={SelectStringHelper.IsArcadeYesnoMenu(startMenu)} entries={entryCount}");
            }

            ImGuiEx.Text($"Play X: {GoldSaucerArcadeRunSession.PlayXTimes(Machine)}");
            ImGuiEx.Text($"Interact pending: {ArcadeMachineSession.IsInteractPending(Machine)}");
            if (ArcadeMachineSession.GetInteractPendingAge(Machine) is { } interactAge)
            {
                ImGuiEx.Text($"Interact pending age: {interactAge.TotalSeconds:F1}s");
            }
            ImGuiEx.Text($"Pending shutdown: {ArcadeMachineSession.IsPendingShutdown(Machine)}");
            ImGuiEx.Text($"Playing final round: {ArcadeMachineSession.IsPlayingFinalRound(Machine)}");
            ImGuiEx.Text($"Remaining: {GoldSaucerArcadeRunSession.GetRemaining(Machine)}");
            ImGuiEx.Text($"Stop at double down (Exit): {Exit}");
            ImGuiEx.Text($"Rounds won this game: {RoundsWonThisGame} / limit {Cfg.MaxRoundsPerGame}");
            ImGuiEx.Text($"Can automate yesno: {CanAutomateMinerYesno()}");
            ImGuiEx.Text($"Duty finder defer: {GoldSaucerArcadeRunSession.IsStopForDutyFinder(Machine)}");
            if (SelectYesnoHelper.TryGetVisible(out var yesno))
            {
                var isDoubleDown = SelectYesnoHelper.IsArcadeDoubleDownYesno(yesno);
                ImGuiEx.Text($"SelectYesno visible — double-down={isDoubleDown}");
            }
            else
            {
                ImGuiEx.Text("SelectYesno: not visible");
            }
        }
    }
}
