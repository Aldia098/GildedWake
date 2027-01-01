// SPDX-License-Identifier: AGPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.Numerics;
using SirenBox.LeapOfFaith.Nav;

namespace SirenBox.LeapOfFaith;

internal enum RunProblem { Fall, Walk, Takeoff, Landing, Pad, Interrupted }

/// <summary>One entry per failed leg. Waiting, replanning and medal verification are not failures.</summary>
internal sealed class RunReport
{
    private readonly int[] counts = new int[Enum.GetValues<RunProblem>().Length];
    private readonly List<(int Trophy, Vector3 Landing)> missed = [];

    public int Total { get; private set; }
    public void Record(RunProblem problem)
    {
        ++counts[(int)problem];
        ++Total;
    }

    public static string Label(RunProblem problem) => problem switch
    {
        RunProblem.Fall => "掉落或传回",
        RunProblem.Walk => "步行受阻",
        RunProblem.Takeoff => "起跳失败",
        RunProblem.Landing => "落点异常",
        RunProblem.Pad => "弹射异常",
        _ => "状态中断"
    };

    public string Summary
    {
        get
        {
            if (Total == 0) return "无失误";
            List<string> parts = [];
            for (int i = 0; i < counts.Length; i++)
                if (counts[i] > 0) parts.Add($"{Label((RunProblem)i)} {counts[i]}");
            return $"失误 {Total} 次（{string.Join("、", parts)}）";
        }
    }

    // A long route can contain many unrelated jumps before one trophy. Only
    // repeated failures at the same landing justify trying to skip that trophy.
    public int MissedLanding(int trophy, Vector3 landing)
    {
        if (trophy < 0) return 0;
        missed.Add((trophy, landing));
        int tries = 0;
        foreach (var entry in missed)
            if (entry.Trophy == trophy && RoutePlanner.SameLanding(entry.Landing, landing)) ++tries;
        return tries;
    }
}