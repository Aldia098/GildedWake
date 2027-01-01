// SPDX-License-Identifier: AGPL-3.0-or-later
// Adapted from the signup button handler in SirenBox v0.2.1.2. See ../NOTICE.md.
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace SirenBox.LeapOfFaith;

// Use the registered event on the owner node for both signup and results.
// A button may have an owner even when its own AtkResNode is absent.
internal static unsafe class LeapButton
{
    public static bool Ready(AtkComponentButton* button) =>
        button != null && button->OwnerNode != null && button->OwnerNode->AtkResNode.IsVisible() && button->IsEnabled;

    public static bool TryClick(AtkUnitBase* addon, AtkComponentButton* button)
    {
        if (addon == null || !addon->IsVisible || !addon->IsReady || !Ready(button))
            return false;

        for (var item = button->OwnerNode->AtkResNode.AtkEventManager.Event; item != null; item = item->NextEvent)
        {
            if (item->State.EventType != AtkEventType.ButtonClick)
                continue;

            addon->ReceiveEvent(AtkEventType.ButtonClick, (int)item->Param, item);
            return true;
        }

        return false;
    }
}
