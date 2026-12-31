// SPDX-License-Identifier: AGPL-3.0-or-later
// Adapted 2026-12-31 from SirenBox v0.2.1.2 by Siren. See ../NOTICE.md.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.IO;
using System.Numerics;
using System.Text.Json;

namespace SirenBox.LeapOfFaith.Nav;

/// <summary>
/// 按关卡手工加的修正，改 <c>Resources/Leap/fixes.json</c> 就生效，不用重算路线图。
/// <paramref name="Walk"/>：走到这里会卡住，绕开；<paramref name="From"/> + <paramref name="To"/>：这一跳容易失败，换别的跳法；
/// <paramref name="Skip"/>：这里的奖牌实际拿不到，不专门去拿。
/// </summary>
public sealed record Correction(Vector3? Walk = null, Vector3? From = null, Vector3? To = null, Vector3? Skip = null, string? Note = null)
{
    public const string FileName = "fixes.json";

    public static IReadOnlyList<Correction> Load(ushort content)
    {
        using var file = typeof(Correction).Assembly.GetManifestResourceStream("Saucy.Leap." + FileName);
        return file != null && JsonSerializer.Deserialize<Dictionary<string, List<Correction>>>(file, Course.Options)!.TryGetValue(content.ToString(), out var list) ? list : [];
    }
}
