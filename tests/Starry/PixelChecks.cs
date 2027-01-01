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
        // Reconstruct occupied pieces in screen coordinates. Include cut-off
        // bottom rows, edge columns, full, empty and widely scattered art.
        foreach ((int w, int h) in new[] { (1, 1), (17, 53), (64, 33), (433, 157), (1684, 224), (1924, 256) })
        foreach (int shape in Enumerable.Range(0, 4))
        {
            var raw = new uint[w * h];
            for (int i = 0; i < raw.Length; i++)
                if (shape == 1 || (shape == 2 && (i * 107 % 11201 < 6 || i == raw.Length - 1)) ||
                    (shape == 3 && (i % w / 32 + 3 * (i / w / 32)) % 5 < 3))
                    raw[i] = 0xff000000u + (uint)i;
            var packed = raw.ToArray();
            var patches = GuidePixels.Pack(packed, w, h, out int rows);
            var restored = new uint[w * h];
            foreach (var patch in patches)
            {
                if (patch.U + patch.W > w || patch.V + patch.H > rows || rows > h)
                    throw new InvalidOperationException("Foreground sheet overflow.");
                for (int y = 0; y < patch.H; y++)
                    Array.Copy(packed, (patch.V + y) * w + patch.U, restored, (patch.Y + y) * w + patch.X, patch.W);
            }
            if (!raw.AsSpan().SequenceEqual(restored))
                throw new InvalidOperationException($"Lost pixels in {w}×{h} foreground, shape {shape}.");
        }
        Console.WriteLine("Sharp art: source-texel coverage on both maps, ribbon, posters and icon passed.");
    }
}
