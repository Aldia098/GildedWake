// SPDX-License-Identifier: AGPL-3.0-or-later
using System;

namespace Saucy;

public partial class PluginUI
{
    private readonly record struct RibbonMeter(float Value, string Label, string Hint)
    {
        public static RibbonMeter? Count(int done, int total, string unit, string hint, float part = 0)
        {
            if (total <= 0 || done < 0 || done > total || !float.IsFinite(part)) return null;
            return new(Math.Min(1, (done + Math.Clamp(part, 0, 1)) / total), $"{done} / {total} {unit}", hint);
        }

        public static RibbonMeter? Countdown(double left, double length, string label, string hint)
        {
            if (!double.IsFinite(length) || !double.IsFinite(left) || length <= 0 || length > 86400 ||
                left < 0 || left > length) return null;
            int seconds = (int)Math.Ceiling(left);
            return new((float)(1 - left / length), $"{label} {seconds / 60}:{seconds % 60:00}", hint);
        }

        public static RibbonMeter? Timeline(long now, long start, long end, int maximum, string label, string hint) =>
            start > 0 && now >= start && now <= end && end > start && end - start <= maximum
                ? Countdown(end - now, end - start, label, hint) : null;

        public static RibbonMeter? Duty(long now, long start, long end, double left, double duration)
        {
            const string hint = "本场倒计时进度";
            if (start > now && start < end && end - start <= 3600) return null;
            if (duration is > 0 and <= 3600 && left > 0 && left <= duration)
                return Countdown(left, duration, "剩余", hint);
            return Timeline(now, start, end, 3600, "剩余", hint);
        }

        public static RibbonMeter? Ticket(int done, int limit, int revealed) =>
            Count(done, limit, "张", "已刮完的张数和本张刮开、选线的进度", Math.Clamp(revealed, 0, 5) / 5f);
    }

    // The solid part of the rail represents confirmed work. For open-ended
    // activities a short travelling light indicates activity without claiming a %.
    private readonly record struct RibbonLight(float Start, float Length, bool Pending)
    {
        public static RibbonLight For(RibbonStatus state, long ms, bool calm)
        {
            if (state.Item is NavItem.Home or NavItem.ChocoboRacing || state.Held || state.Won || state.Fraction >= 1)
                return default;
            bool pending = state.Fraction == 0;
            if (calm && !pending) return default;
            float span = pending ? 1 : state.Fraction;
            float length = Math.Min(pending ? .105f : .055f, span);
            float phase = calm ? 0 : .5f - .5f * MathF.Cos(Math.Max(0, ms) % 3400 * MathF.Tau / 3400f);
            return new((span - length) * phase, length, pending);
        }
    }
}
