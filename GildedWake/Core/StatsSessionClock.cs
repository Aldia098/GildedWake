using System;
using System.Linq;

namespace Saucy;

public static class StatsBonusHelper
{
    public static int ApplyMgpBonus(int numMgp)
    {
        double multiplier = 1;
        var localPlayer = Svc.Objects.LocalPlayer;
        if (localPlayer == null)
        {
            return numMgp;
        }

        var jackpot = localPlayer.StatusList.FirstOrDefault(x => x.StatusId == 902);
        if (jackpot != null)
        {
            multiplier += (double)jackpot.Param / 100;
        }

        if (localPlayer.StatusList.Any(x => x.StatusId == 1079))
        {
            multiplier += 0.15;
        }

        return (int)Math.Round(Math.Ceiling(numMgp * multiplier), 0);
    }
}

internal static class StatsSessionClock
{
    private static DateTime? triadSinceUtc;
    private static DateTime? cuffSinceUtc;
    private static DateTime? limbSinceUtc;
    private static DateTime? minerSinceUtc;
    private static DateTime? airForceSinceUtc;
    private static DateTime? brawlerSinceUtc;
    private static DateTime? chocoboRacingSinceUtc;
    private static DateTime? mahjongSinceUtc;
    private static readonly DateTime?[] MachineSinceUtc = new DateTime?[GoldSaucerArcadeMachineHelper.All.Length];

    public static void MarkTriadActive() => Mark(ref triadSinceUtc);

    public static void MarkCuffActive() => Mark(ref cuffSinceUtc);

    public static void MarkLimbActive() => Mark(ref limbSinceUtc);

    public static void MarkMinerActive() => Mark(ref minerSinceUtc);

    public static void MarkAirForceActive() => Mark(ref airForceSinceUtc);
    public static void MarkBrawlerActive() => Mark(ref brawlerSinceUtc);
    public static void MarkChocoboRacingActive() => Mark(ref chocoboRacingSinceUtc);
    public static void MarkMahjongActive() => Mark(ref mahjongSinceUtc);

    public static void MarkMachineActive(GoldSaucerArcadeMachine machine) => Mark(ref MachineSinceUtc[(int)machine]);

    public static void ResetAll()
    {
        triadSinceUtc = null;
        cuffSinceUtc = null;
        limbSinceUtc = null;
        minerSinceUtc = null;
        airForceSinceUtc = null;
        brawlerSinceUtc = null;
        chocoboRacingSinceUtc = null;
        mahjongSinceUtc = null;
        Array.Clear(MachineSinceUtc);
    }

    public static double GetTriadElapsedHours() => GetElapsedHours(triadSinceUtc);

    public static double GetCuffElapsedHours() => GetElapsedHours(cuffSinceUtc);

    public static double GetLimbElapsedHours() => GetElapsedHours(limbSinceUtc);

    public static double GetMinerElapsedHours() => GetElapsedHours(minerSinceUtc);

    public static double GetAirForceElapsedHours() => GetElapsedHours(airForceSinceUtc);
    public static double GetBrawlerElapsedHours() => GetElapsedHours(brawlerSinceUtc);
    public static double GetChocoboRacingElapsedHours() => GetElapsedHours(chocoboRacingSinceUtc);
    public static double GetMahjongElapsedHours() => GetElapsedHours(mahjongSinceUtc);

    public static double GetMachineElapsedHours(GoldSaucerArcadeMachine machine) => GetElapsedHours(MachineSinceUtc[(int)machine]);

    private static void Mark(ref DateTime? sinceUtc) => sinceUtc ??= DateTime.UtcNow;

    private static double GetElapsedHours(DateTime? sinceUtc)
    {
        var start = sinceUtc ?? C.SessionStartTime;
        if (start == default || start.Year < 2020 || start > DateTime.UtcNow)
        {
            start = DateTime.UtcNow;
        }

        return Math.Max((DateTime.UtcNow - start).TotalHours, 1.0 / 60.0);
    }
}
