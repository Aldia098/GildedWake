// SPDX-License-Identifier: AGPL-3.0-or-later
// Adapted 2026-12-31 from SirenBox v0.2.1.2 by Siren. See ../NOTICE.md.

namespace SirenBox.LeapOfFaith;

/// <summary>Use the host log, without separate files or client data dumps.</summary>
public static class Journal
{
    public static void Write(string message) => Svc.Log.Debug($"[跳跳乐] {message}");
}
