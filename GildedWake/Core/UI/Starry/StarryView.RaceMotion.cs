using System;
using System.Numerics;

namespace Saucy;

public partial class PluginUI
{
    // The game can leave Progress unchanged for three seconds, then advance it
    // by 9-11 ticks out of 255. The local racer still moves between those samples.
    // Only the drawing consumes this state. All numeric readouts use GuideRace.
    private sealed class RaceMotion
    {
        // Leave room for one missed packet (up to 19/255 in race recordings).
        private const float MaxLead = .09f;
        private int course = -1;
        private double lastDraw, sampleAt, lastMove, duration;
        private Vector2? previous;
        private float sample, painted, pending, correction, from;

        public float Read(double now, GuideRace race, float fraction, Vector2? position, bool calm, bool held)
        {
            double elapsed = now - lastDraw;
            bool reset = calm || !race.InRace || race.Ended || course != race.Scene ||
                elapsed is < 0 or > .5 || fraction >= 1 || fraction < sample || fraction - sample > MaxLead;
            course = race.InRace ? race.Scene : -1;
            lastDraw = now;
            if (reset || held || !race.Running)
            {
                if (reset || fraction != sample) painted = fraction;
                previous = !held && race.Running ? position : null;
                pending = correction = 0;
                lastMove = double.NegativeInfinity;
                sampleAt = now;
                sample = fraction;
                from = painted;
                duration = 0;
                return painted;
            }

            // The banner and its gauge can be drawn in the same ImGui frame.
            if (elapsed == 0) return painted;
            float dt = (float)elapsed;
            float distance = previous is { } a && position is { } b ? Vector2.Distance(a, b) : 0;
            previous = position;
            // Reject warps. Buffer small batches of real displacement so mismatched
            // simulation and rendering rates do not give a sequence of short hops.
            if (distance is > 0 and < .01f)
            {
                pending += distance;
                lastMove = now;
            }

            if (now - lastMove < .3)
            {
                if (fraction != sample)
                {
                    // Course length is approximate and the bird can change lanes.
                    // Pay back the difference gradually, never reversing direction.
                    correction = fraction - (painted + pending);
                    sampleAt = now;
                    sample = fraction;
                }
                duration = 0;
                float step = MathF.Min(pending * (1 - MathF.Exp(-dt / .125f)), .025f * dt);
                pending -= step;
                float adjust = Math.Clamp(correction * (1 - MathF.Exp(-dt / 1.3f)), -.22f * step, .32f * step);
                correction -= adjust;
                // Stop on stale telemetry. Only the game can award the finish.
                float limit = MathF.Min(.999f, sample + MaxLead);
                return painted = MathF.Max(painted, MathF.Min(limit, painted + step + adjust));
            }

            // Position unavailable. Interpolate measured progress at the observed
            // cadence, including multi-second updates. Never extrapolate on a timer.
            pending = correction = 0;
            double age = now - sampleAt;
            if (duration > 0)
                painted = float.Lerp(from, sample, (float)Math.Clamp(age / duration, 0, 1));
            if (fraction != sample || duration == 0 && painted < fraction)
            {
                from = painted;
                duration = from < fraction ? Math.Clamp(fraction == sample ? .1 : age, .001, 4) : 0;
                if (fraction - from > .01f)
                    duration = Math.Max(duration * 1.04, (fraction - from) / .017);
                sampleAt = now;
                sample = fraction;
            }
            return painted;
        }
    }
}
