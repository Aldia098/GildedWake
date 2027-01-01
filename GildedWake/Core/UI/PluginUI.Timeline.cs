using Saucy.Resources.Games;
using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using GateType = Saucy.Framework.Module.GateType;

namespace Saucy;

public partial class PluginUI
{
    private static NavItem EventPage(GateType type) => type switch
    {
        GateType.AirForceOne => NavItem.AirForceOne,
        GateType.SliceIsRight => NavItem.SliceIsRight,
        GateType.AnyWayTheWindBlows => NavItem.AnyWayTheWindBlows,
        GateType.LeapOfFaith => NavItem.LeapOfFaith,
        GateType.Cliffhanger => NavItem.Cliffhanger,
        _ => NavItem.Timeline
    };

    private static int MaskOf(NavItem item)
    {
        int index = Array.FindIndex(GoldSaucerGateTimeline.GateTypes, t => EventPage(t) == item);
        return index < 0 ? 0 : 1 << index;
    }

    private static string FormatTimelineStart(long slot, long now)
    {
        var local = DateTimeOffset.FromUnixTimeSeconds(slot).ToLocalTime();
        return slot - now < 86400 ? local.ToString("HH:mm") : local.ToString("M 月 d 日 HH:mm", CultureInfo.CurrentCulture);
    }

    private long _scheduleSecond = -1;
    private int _scheduleMask;
    private readonly ShowTime[] _program = new ShowTime[18];

    private static string Countdown(long seconds)
    {
        seconds = Math.Max(0, seconds);
        return seconds >= 3600 ? $"{seconds / 3600}:{seconds / 60 % 60:00}:{seconds % 60:00}" : $"{seconds / 60:00}:{seconds % 60:00}";
    }

    // Predict a bounded number of slots, then filter the rows. Never search for a
    // matching slot in an unbounded loop on the game's drawing thread.
    private ShowTime[] Schedule()
    {
        long now = GoldSaucerGateTimeline.Now;
        int mask = ChosenEvents();
        if (_scheduleSecond != now || mask != _scheduleMask)
        {
            _scheduleSecond = now;
            _scheduleMask = mask;
            var pinned = GoldSaucerGateTimeline.Current(now);
            for (int i = 0; i < _program.Length; i++)
            {
                var gate = i == 0 ? pinned.Gate : GoldSaucerGateTimeline.Predict(pinned.Gate.Slot + i * GoldSaucerGateTimeline.SlotSeconds);
                bool current = i == 0 && pinned.State != TimelineState.Coming;
                var clock = Countdown((current ? pinned.EndsAt : gate.Slot) - now);
                string phase = current ? pinned.State == TimelineState.Entry ? "报名中" : "进行中" : "距离开场";
                _program[i] = new(EventPage(gate.Type), current ? phase : clock, GoldSaucerGateTimeline.IsShown(mask, gate),
                    $"{FormatTimelineStart(gate.Slot, now)}  {gate.Variant.Localized} · {phase} {clock}", current);
            }
        }
        return _program;
    }

    private void DrawTimelinePanel()
    {
        var now = GoldSaucerGateTimeline.Now;
        var cfg = C.GoldSaucerGates;
        var (held, change) = TriadBattlehallCup.GetSchedule(now);
        _view!.TimelinePage(new(Schedule(), item => (cfg.TimelineGateFilter & MaskOf(item)) != 0,
            (item, on) =>
            {
                int bit = MaskOf(item);
                cfg.TimelineGateFilter = on ? cfg.TimelineGateFilter | bit : cfg.TimelineGateFilter & ~bit;
                C.Save();
            },
            () => { cfg.TimelineGateFilter = GoldSaucerGateTimeline.AllGateMask; C.Save(); },
            Setting(cfg.TimelineNotifyOnEntry, on => cfg.TimelineNotifyOnEntry = on),
            Setting(cfg.TimelineQuietInDuty, on => cfg.TimelineQuietInDuty = on),
            Setting(cfg.TimelineNotifySound, on => cfg.TimelineNotifySound = on),
            cfg.TimelineNotifyOnEntry && cfg.TimelineNotifySound ? GuideSound() : default,
            OpenSoundFolder, TriadOpenTournament.SignUpStatus,
            Loc.Format(held ? GamesStrings.RunsUntilX : GamesStrings.StartX, FormatTimelineStart(change, now))));
    }

    private static int ChosenEvents()
    {
        int mask = 0;
        for (int i = 0; i < GoldSaucerGateTimeline.GateTypes.Length; i++)
            if (GoldSaucerGateRunner.IsChosen(GoldSaucerGateTimeline.GateTypes[i])) mask |= 1 << i;
        return mask;
    }

    private static string SoundsPath => Path.Combine(Svc.PluginInterface.AssemblyLocation.Directory!.FullName, "Sounds");
    private string[]? _soundList;
    private long _nextSoundCheck;
    private Pick GuideSound()
    {
        if (_soundList == null || Environment.TickCount64 >= _nextSoundCheck)
        {
            _nextSoundCheck = Environment.TickCount64 + 5000;
            try
            {
                _soundList = Directory.Exists(SoundsPath)
                    ? [.. Directory.GetFiles(SoundsPath, "*.mp3").Select(file => Path.GetFileNameWithoutExtension(file)).Order()] : [];
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { _soundList = []; }
        }
        return new(C.SelectedSound, _soundList, i => { C.SelectedSound = _soundList[i]; C.Save(); });
    }
    private void OpenSoundFolder()
    {
        Directory.CreateDirectory(SoundsPath);
        Process.Start("explorer.exe", SoundsPath);
        _nextSoundCheck = 0;
    }
}
