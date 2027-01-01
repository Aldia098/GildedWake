using ECommons.Automation.UIInput;
using ECommons.Throttlers;
using ECommons.UIHelpers.AddonMasterImplementations;
using Saucy.Framework;
using System;
using static ECommons.GenericHelpers;

namespace Saucy.TripleTriad;

internal static unsafe class TriadMatchRegistrationAutomation
{
    private const int MatchAcceptRetryCooldownFrames = 15;
    private const int DismissRetryMs = 750;
    private const string DismissThrottleKey = "TriadRequestQuit";

    private const string MatchingWindowName = "LovmConfirm"; // Shared by Lord of Verminion (1) and Triple Triad (2)
    private const int MatchingGameTriad = 2;
    private const uint MatchingRegisterButtonId = 35;

    private static int framesSinceMatchAcceptAttempt;

    public static void ResetSession() => framesSinceMatchAcceptAttempt = 0;

    public static void Tick()
    {
        var action = GetRequestAction();
        if (action == TriadRequestAction.Challenge)
        {
            TriadRewardDropTracker.ResetSnapshot();
            TryAccept();
        }
        else if (action == TriadRequestAction.Decline && TryDismiss())
        {
            TriadRematchAutomation.ClearPendingRegistrationDismiss();
        }
    }

    private static TriadRequestAction GetRequestAction()
    {
        if (TriadCardTour.IsRunning)
        {
            return TriadCardTour.GetRequestAction();
        }

        if (TriadRunSession.ShouldContinue())
        {
            return TriadRequestAction.Challenge;
        }

        return TriadRematchAutomation.PendingRegistrationDismiss ? TriadRequestAction.Decline : TriadRequestAction.Wait;
    }

    public static void TickMatching()
    {
        if (TriadOpenTournament.TryGetReadyWindow(MatchingWindowName, out var window) &&
            window->AtkValuesCount > 0 && window->AtkValues[0].Int == MatchingGameTriad &&
            EzThrottler.Throttle("Saucy.TriadMatching", 1000) &&
            AddonButton.TryClick(window, MatchingRegisterButtonId))
        {
            Svc.Log.Info("[TriadMatching] Opponent found, registering for the match.");
        }
    }

    public static bool TryDismiss()
    {
        if (!TriadLocalClientStructs.TryGetRequest(out var request))
        {
            return true;
        }

        var addon = &request->AtkUnitBase;

        if (!IsAddonReady(addon) || !EzThrottler.Check(DismissThrottleKey))
        {
            return false;
        }

        // Click Quit once and let the client finish the NPC interaction. Hiding
        // the window locally does not confirm a decline and can mask a retry.
        var quit = new AddonMaster.TripleTriadRequest(addon).QuitButton;
        if (!AddonButton.TryClick(addon, quit))
        {
            return false;
        }

        EzThrottler.Throttle(DismissThrottleKey, DismissRetryMs);
        return !TriadUiState.IsMatchRegistrationVisible();
    }

    private static void TryAccept()
    {
        try
        {
            if (!TriadLocalClientStructs.TryGetRequest(out var request))
            {
                framesSinceMatchAcceptAttempt = 0;
                return;
            }

            var addon = &request->AtkUnitBase;

            if (framesSinceMatchAcceptAttempt > 0)
            {
                framesSinceMatchAcceptAttempt--;
                return;
            }

            if (!IsAddonReady(addon))
            {
                return;
            }

            var challengeButton = addon->GetComponentButtonById(41);
            if (challengeButton is not null && challengeButton->AtkResNode is not null &&
                challengeButton->AtkResNode->IsVisible())
            {
                try
                {
                    challengeButton->ClickAddonButton(addon);
                    addon->Update(0);
                }
                catch (Exception clickEx)
                {
                    Svc.Log.Verbose(clickEx, "[TriadMatchRegistrationAutomation] Challenge button click failed");
                }
            }

            framesSinceMatchAcceptAttempt = MatchAcceptRetryCooldownFrames;

            if (TriadRunSession.PlayUntilAllCardsDropOnce)
            {
                TriadCardFarmSession.EnsureArmed();
                TriadCardFarmSession.SyncDisplay(TriadRunTarget.Resolve());
            }

            TriadRewardDropTracker.SnapshotAtMatchStart();
        }
        catch (Exception ex)
        {
            Svc.Log.Error(ex, "[TriadMatchRegistrationAutomation] TryAccept failed");
        }
    }
}
