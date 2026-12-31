// SPDX-License-Identifier: AGPL-3.0-or-later
// Adapted 2026-12-31 from SirenBox v0.2.1.2 by Siren. See ../NOTICE.md.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.IO;
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Text;
using Dalamud.Game.ClientState.Conditions;

namespace SirenBox.LeapOfFaith;

/// <summary>Keep the frame clock for jump timing. No per-frame position files.</summary>
public sealed class MotionRecorder
{
    private readonly Stopwatch clock = new();
    public double Elapsed => clock.Elapsed.TotalSeconds;
    public void Start() => clock.Restart();
    public string Stop(string name)
    {
        clock.Stop();
        return $"{name} · {Elapsed:F1}s";
    }
}
