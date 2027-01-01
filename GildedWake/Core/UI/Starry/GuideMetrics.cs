using System;

namespace Saucy;

public partial class PluginUI
{
    // One logical pixel is one CSS pixel in the evening reference. The body sets Unit for
    // layout, sprites, hit testing and text. A 2x host previously made 16px text 32px
    // instead of 28px on a 175% desktop and dropped an entire column of the library.
    internal static class GuideMetrics
    {
        // Compensate for the lighter coverage of the host's glyph rasterizer, especially
        // on 14-16px menu text, without compositing a second displaced copy of the text.
        public static float InkWeight(int logical) => logical is >= 14 and <= 17 ? 1.45f : 1.32f;
        // Preserve the existing on-disk values 1..6. Zero was the old capped
        // setting. Convert it once using the scale of the first visible window.
        public const int FollowHost = 1;
        public static readonly string[] Options = ["跟随卫月", "100%", "125%", "150%", "175%", "200%"];
        public static int Upgrade(int saved, float host) => saved switch
        {
            0 when float.IsFinite(host) && host > 1.75f => 5,
            >= FollowHost and <= 6 => saved,
            _ => FollowHost
        };

        public static ReadOnlySpan<int> DisplaySizes => [12, 13, 14, 15, 17, 18, 19, 20, 22, 24];

        public static float Scale(float host, int choice)
        {
            if (!float.IsFinite(host) || host <= 0) host = 1;
            float target = choice is >= 2 and <= 6 ? 1f + (choice - 2) * .25f : host;
            return MathF.Max(1, MathF.Round(16 * target)) / 16f;
        }

        // Rasterize each size on its final device grid. Only the host applies global scaling.
        public static float Pixels(int logical, float scale) => MathF.Max(1, MathF.Round(logical * scale, MidpointRounding.AwayFromZero));
    }
}
