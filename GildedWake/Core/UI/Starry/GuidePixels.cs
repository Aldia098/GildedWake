using Dalamud.Bindings.ImGui;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Numerics;
using System.Runtime.InteropServices;

namespace Saucy;

// Keep Dalamud's sampler untouched. Whole sprites get one texel per screen pixel.
// Sparks are sparse enough to submit directly as a few runs in the same draw list.
internal sealed class GuidePixels(GuidePixels.Upload upload) : IDisposable
{
    internal delegate (ImTextureID Id, IDisposable Lease) Upload(int w, int h, ReadOnlySpan<uint> rgba);
    private const int PixelBudget = 16 * 1024 * 1024; // 64 MiB of resident RGBA surfaces
    private const int SourceBudget = 4 * 1024 * 1024; // 16 MiB of decoded source art
    private readonly Dictionary<string, Sheet> sheets = new(StringComparer.Ordinal);
    private readonly Dictionary<Tile, Surface> cache = [];
    private int resident, decoded;

    private readonly record struct Tile(Sheet Sheet, int Frame, int Width, int Height, Grid Grid);
    private sealed class Surface(ImTextureID id, IDisposable lease, int tick, int w, int h, int originalHeight, Patch[]? patches)
    {
        public readonly ImTextureID Id = id;
        public readonly IDisposable Lease = lease;
        public int Used = tick;
        public int Count => w * h;

        public void Paint(Vector2 a, Vector2 b, uint color)
        {
            var draw = ImGui.GetWindowDrawList();
            if (patches == null)
            {
                draw.AddImage(Id, a, b, Vector2.Zero, Vector2.One, color);
                return;
            }
            // The same texture stays bound. Even while borrowing the old frame
            // during a resize, adjacent rectangles must share the rounded edge.
            var scale = (b - a) / new Vector2(w, originalHeight);
            var bounds = new Vector2(w, h);
            foreach (var block in patches)
            {
                var size = new Vector2(block.W, block.H);
                var pos = new Vector2(block.X, block.Y);
                var uv = new Vector2(block.U, block.V);
                var p = a + Vector2.Round(pos * scale);
                var q = a + Vector2.Round((pos + size) * scale);
                if (q.X > p.X && q.Y > p.Y)
                    draw.AddImage(Id, p, q, uv / bounds, (uv + size) / bounds, color);
            }
        }
    }

    // See preview/src/pack-pixels.cjs. Index the resource once, then inflate on demand.
    private sealed class Sheet(BinaryReader reader, string name)
    {
        public readonly bool Ribbon = name.StartsWith("mini-", StringComparison.Ordinal);
        public readonly int Width = reader.ReadUInt16(), Height = reader.ReadUInt16();
        public readonly int Frames = reader.ReadByte();
        public readonly bool Sparse = reader.ReadBoolean();
        public readonly int Bytes = reader.ReadInt32(), Length = reader.ReadInt32();
        public readonly long Offset = reader.BaseStream.Position;
        public int Used;
        public uint[]? Data;
        public int[]? Starts;
        public int TargetW, TargetH, Changed;
    }

    private static Stream Source() => typeof(GuidePixels).Assembly.GetManifestResourceStream("Starry.Guide.pixels")
        ?? throw new InvalidDataException("Missing guide pixels");

    private void Index()
    {
        using var file = Source();
        using var reader = new BinaryReader(file);
        if (!reader.ReadBytes(4).AsSpan().SequenceEqual("GWP1"u8)) throw new InvalidDataException("Guide pixels version");
        while (file.Position < file.Length)
        {
            var name = reader.ReadString();
            var sheet = new Sheet(reader, name);
            sheets.Add(name, sheet);
            file.Seek(sheet.Length, SeekOrigin.Current);
        }
    }

    private uint[] Decode(Sheet sheet)
    {
        if (sheet.Data != null) return sheet.Data;
        var words = new uint[sheet.Bytes / 4];
        using var file = Source();
        file.Position = sheet.Offset;
        using var input = new ZLibStream(file, CompressionMode.Decompress);
        input.ReadExactly(MemoryMarshal.AsBytes(words.AsSpan()));
        if (sheet.Sparse)
        {
            sheet.Starts = new int[sheet.Frames];
            int pos = 0;
            for (int i = 0; i < sheet.Frames; i++)
            {
                sheet.Starts[i] = pos;
                pos += 1 + (int)words[pos] * 2;
            }
        }
        while (decoded + words.Length > SourceBudget)
        {
            Sheet? oldest = null;
            foreach (var other in sheets.Values)
                if (other.Data != null && (oldest == null || other.Used < oldest.Used)) oldest = other;
            if (oldest == null) break;
            decoded -= oldest.Data!.Length;
            oldest.Data = null;
        }
        decoded += words.Length;
        return sheet.Data = words;
    }

    // A browser snaps the canvas size in logical pixels before mapping to the display.
    // Keep the subpixel phase when several layers share that canvas. A tie belongs to
    // the preceding texel. First and last edges always meet the neighbouring tile.
    internal readonly record struct Grid(Vector2 Offset, Vector2 Extent)
    {
        public static Grid Canvas(Vector2 size, float unit) => new(Vector2.Zero, Vector2.Round(size / unit) * unit);
        public int X(int i, int source, int target) => Edge(i, source, target, Offset.X, Extent.X);
        public int Y(int i, int source, int target) => Edge(i, source, target, Offset.Y, Extent.Y);

        private static int Edge(int i, int source, int target, float offset, float span)
        {
            if (i == 0) return 0;
            if (i == source) return target;
            if (span <= 0) return (2 * i * target + source) / (2 * source);
            return Math.Clamp((int)MathF.Floor(.5f + offset + i * span / source), 0, target);
        }
    }

    private void Overlay(Sheet sheet, int frame, Vector2 origin, int w, int h, uint tint, Grid grid)
    {
        var words = Decode(sheet);
        int i = sheet.Starts![frame];
        int runs = (int)words[i++];
        var dl = ImGui.GetWindowDrawList();
        for (int n = 0; n < runs; n++)
        {
            int run = (int)words[i++], y = run >> 20;
            uint color = words[i++];
            if (tint != uint.MaxValue)
                color = (color & 0xffffffu) | ((((color >> 24) * (tint >> 24) + 127) / 255) << 24);
            int l = grid.X(run & 1023, sheet.Width, w), r = grid.X(run >> 10 & 1023, sheet.Width, w);
            int t = grid.Y(y, sheet.Height, h), b = grid.Y(y + 1, sheet.Height, h);
            if (r > l && b > t) dl.AddRectFilled(origin + new Vector2(l,t), origin + new Vector2(r,b), color);
        }
    }

    internal static void Scale(ReadOnlySpan<uint> pixels, int sw, int sh, Span<uint> target, int w, int h, Grid grid = default)
    {
        Span<int> columns = stackalloc int[sw + 1];
        for (int i = 0; i <= sw; i++) columns[i] = grid.X(i, sw, w);
        for (int y = 0; y < sh; y++)
        {
            int top = grid.Y(y, sh, h), bottom = grid.Y(y + 1, sh, h);
            if (bottom == top) continue;
            var row = target.Slice(top * w, w);
            for (int x = 0; x < sw; x++) row[columns[x]..columns[x + 1]].Fill(pixels[y * sw + x]);
            for (int j = top + 1; j < bottom; j++) row.CopyTo(target.Slice(j * w, w));
        }
    }

    private void Evict(int count, int tick)
    {
        while (resident + count > PixelBudget)
        {
            Tile victim = default;
            int oldest = tick;
            foreach (var (key, image) in cache)
            {
                if (image.Used >= oldest) continue;
                oldest = image.Used;
                victim = key;
            }
            // Never release a handle that is part of the current frame's draw list.
            if (oldest == tick) break;
            var removed = cache[victim];
            removed.Lease.Dispose();
            cache.Remove(victim);
            resident -= removed.Count;
        }
    }

    internal readonly record struct Patch(int X, int Y, int W, int H, int U, int V);

    // The 48 full-size foreground frames can exceed the whole 64 MiB cache at
    // 175% scale. Pack only occupied strips into one surface per frame. The
    // destination never leads the source, so the rented buffer doubles as output.
    internal static Patch[] Pack(Span<uint> rgba, int w, int h, out int rows)
    {
        const int step = 32;
        var patches = new List<Patch>();
        int u = 0, v = 0;
        rows = 1;
        for (int y = 0; y < h; y += step)
        {
            int high = Math.Min(step, h - y), start = -1;
            for (int x = 0; x < w + step; x += step)
            {
                bool occupied = false;
                if (x < w)
                {
                    int wide = Math.Min(step, w - x);
                    for (int i = 0; i < high && !occupied; i++)
                        occupied = rgba.Slice((y + i) * w + x, wide).ContainsAnyExcept(0u);
                }
                if (occupied)
                {
                    if (start < 0) start = x;
                    continue;
                }
                if (start < 0) continue;
                int end = Math.Min(x, w);
                while (start < end)
                {
                    if (u == w) { u = 0; v += step; }
                    int n = Math.Min(w - u, end - start);
                    patches.Add(new(start, y, n, high, u, v));
                    for (int i = 0; i < high; i++)
                        rgba.Slice((y + i) * w + start, n).CopyTo(rgba.Slice((v + i) * w + u, n));
                    rows = Math.Max(rows, v + high);
                    u += n;
                    start += n;
                }
                start = -1;
            }
        }
        return patches.ToArray();
    }

    private Surface Create(Tile tile, int tick)
    {
        var (sheet, frame, w, h, grid) = tile;
        var src = Decode(sheet);
        int count = w * h;
        var rented = ArrayPool<uint>.Shared.Rent(count);
        try
        {
            var dst = rented.AsSpan(0, count);
            Scale(src.AsSpan(frame * sheet.Width * sheet.Height), sheet.Width, sheet.Height, dst, w, h, grid);
            int rows = h;
            Patch[]? patches = null;
            // Keep the 48 alternating foreground poses and the remaining scene layers resident.
            if (sheet.Ribbon && sheet.Frames == 24 && sheet.Width is 336 or 480 && sheet.Height == 64 && count > PixelBudget / 52)
                patches = Pack(dst, w, h, out rows);
            count = w * rows;
            Evict(count, tick);
            var (id, lease) = upload(w, rows, dst[..count]);
            var image = new Surface(id, lease, tick, w, rows, h, patches);
            cache.Add(tile, image);
            resident += count;
            return image;
        }
        finally { ArrayPool<uint>.Shared.Return(rented); }
    }

    internal bool Draw(string name, Vector2 a, Vector2 b, uint color, Vector2 uv, Grid grid)
    {
        if (sheets.Count == 0) Index();
        if (!sheets.TryGetValue(name, out var sheet)) return false;
        a = Vector2.Round(a);
        b = Vector2.Round(b);
        int w = (int)(b.X - a.X), h = (int)(b.Y - a.Y);
        if (w <= 0 || h <= 0 || color >> 24 == 0) return true;
        if (w > 16384 || h > 16384 || w * h > PixelBudget) return false;
        int pose = sheet.Frames == 1 ? 0 : (int)MathF.Round(uv.Y * 4) * 6 + (int)MathF.Round(uv.X * 6);
        int tick = sheet.Used = ImGui.GetFrameCount();
        if (sheet.Sparse)
        {
            Overlay(sheet, pose, a, w, h, color, grid);
            return true;
        }

        var tile = new Tile(sheet, pose, w, h, grid);
        // While resizing, reuse the previous sample for at most two settled frames.
        // This avoids uploading a new multi-megabyte backdrop for every mouse delta.
        if (w * h >= 100000 && (sheet.TargetW != w || sheet.TargetH != h))
        {
            sheet.TargetW = w;
            sheet.TargetH = h;
            sheet.Changed = tick;
        }
        if (!cache.TryGetValue(tile, out var image))
        {
            if (w * h >= 100000 && tick - sheet.Changed < 2)
                foreach (var (other, candidate) in cache)
                    if (other.Sheet == sheet && other.Frame == pose && (image == null || candidate.Used > image.Used))
                        image = candidate;
            image ??= Create(tile, tick);
        }
        image.Used = tick;
        image.Paint(a, b, color);
        return true;
    }

    public void Dispose()
    {
        foreach (var image in cache.Values) image.Lease.Dispose();
        cache.Clear();
        sheets.Clear();
        resident = decoded = 0;
    }
}
