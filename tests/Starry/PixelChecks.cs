using System;
using System.Linq;
using System.Numerics;

namespace Saucy;

internal static class PixelChecks
{
    // Invert the drawing code: sample the centre of each physical pixel directly
    // from a numbered source. Ties in a pixelated browser canvas go to the left.
    internal static void Run()
    {
        static int Index(int i, int dim, double span) =>
            Math.Clamp((int)Math.Ceiling((i + .5) * dim / span) - 1, 0, dim - 1);

        static void Verify(int sw, int sh, int w, int h, float scale)
        {
            var grid = GuidePixels.Grid.Canvas(new Vector2(w, h), scale);
            var source = Enumerable.Range(1, sw * sh).Select(n => (uint)n).ToArray();
            var result = new uint[w * h];
            GuidePixels.Scale(source, sw, sh, result, w, h, grid);
            for (int y = 0; y < h; y++)
            {
                int first = Index(y, sh, grid.Extent.Y) * sw;
                for (int x = 0; x < w; x++)
                    if (result[y * w + x] != source[first + Index(x, sw, grid.Extent.X)])
                        throw new InvalidOperationException($"Grid drift for {sw}×{sh} → {w}×{h} at {x},{y}.");
            }
        }

        Verify(400, 280, 1474, 1032, 1.75f);
        Verify(584, 200, 2149, 736, 1.75f);
        Verify(480, 64, 1684, 224, 1.75f);
        Verify(160, 112, 483, 337, 1.25f);
        Verify(160, 112, 139, 97, 1);
        Verify(32, 32, 64, 64, 2);
        Console.WriteLine("Sharp art: source-texel coverage on both maps, ribbon, posters and icon passed.");
    }
}
