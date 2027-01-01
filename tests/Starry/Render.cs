// Tiny offline ImDrawData renderer. Uses only the local fonts and the same textures embedded in the UI project.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Numerics;
using System.Runtime.InteropServices;
using Dalamud.Bindings.ImGui;

namespace Saucy;

internal static unsafe class Render
{
    private sealed record Pixels(int Width, int Height, uint[] Data);
    private static readonly Dictionary<ulong, Pixels> Textures = [];
    private static readonly Dictionary<string, ulong> Art = [];
    private static readonly HashSet<string> Seen = [];
    private static ulong next = 10000;
    public static int Uploads => (int)next - 10000;
    public static int SharpSources => Seen.Count - Art.Count;
    public static void Release()
    {
        PixelsAtSize.Dispose();
        if (Textures.Keys.Any(id => id >= 10000))
            throw new InvalidOperationException("An uploaded texture survived view disposal.");
    }
    private sealed class Lease(ulong id) : IDisposable
    {
        public void Dispose() => Textures.Remove(id);
    }
    private static readonly GuidePixels PixelsAtSize = new((w, h, data) =>
    {
        ulong id = next++;
        Textures[id] = new(w,h,data.ToArray());
        return (id, new Lease(id));
    });
    public static int Drawn => Seen.Count;
    private static readonly Dictionary<(float Scale, int Logical), ImFontPtr> Faces = [];
    private sealed class RestoreFont : IDisposable
    {
        public void Dispose() => ImGui.PopFont();
    }
    public static float Density { get; set; } = 1;
    public static IDisposable? UseSize(int logical)
    {
        if (!Faces.TryGetValue((Density, logical), out var face)) return null;
        ImGui.PushFont(face);
        return new RestoreFont();
    }

    public static void Init(ImGuiIOPtr io)
    {
        fixed(ushort* ranges=PluginUI.GuideFontRanges)
        {
            ImFontPtr LoadFace(string file, int size, float scale, ushort* coverage)
            {
                var config = ImGui.ImFontConfig();
                try
                {
                    config.PixelSnapH = size == 16;
                    config.RasterizerMultiply = PluginUI.GuideMetrics.InkWeight(size);
                    config.OversampleH = config.OversampleV = 1;
                    return io.Fonts.AddFontFromFileTTF(file, PluginUI.GuideMetrics.Pixels(size,scale),config,coverage);
                }
                finally { config.Destroy(); }
            }
            // Reproduce both the base CSS grid and the device-sized glyphs of a 175% desktop.
            // Scaling a screenshot or io.FontGlobalScale alone would magnify the 16px raster.
            foreach (float scale in new[] { 1f, 1.75f })
            {
                var fontPath=System.IO.Path.Combine(AppContext.BaseDirectory,"Guide.ttf");
                var displayPath=System.IO.Path.Combine(AppContext.BaseDirectory,"GuideDisplay.ttf");
                Faces[(scale,16)]=LoadFace(fontPath,16,scale,ranges);
                foreach (int logical in PluginUI.GuideMetrics.DisplaySizes)
                    Faces[(scale,logical)]=LoadFace(displayPath,logical,scale,ranges);
            }
            if (!io.Fonts.Build()) throw new Exception("Font could not be built");
            foreach (var ((scale,size),font) in Faces)
            {
                if (font.FontSize!=PluginUI.GuideMetrics.Pixels(size,scale)) throw new Exception($"Bad raster {size} at {scale}");
                foreach(char symbol in "★☆→·%赛程体力最高速度加速持久适应经验级金碟夜航全部功能陆行鸟培养")
                    if(font.FindGlyphNoFallback(symbol)==null) throw new Exception("Missing meter glyph "+symbol+" at "+size);
            }
        }
        // Full Chinese glyph coverage can spill onto additional atlas pages.
        for (int page = 0; page < io.Fonts.Textures.Size; page++)
        {
            byte* p;
            int w,h;
            io.Fonts.GetTexDataAsAlpha8(page, &p, &w, &h);
            uint[] data = new uint[w*h];
            for(int i=0;i<data.Length;i++) data[i]=0xffffffu | ((uint)p[i]<<24);
            ulong textureId = 1UL + (ulong)page;
            Textures[textureId] = new(w,h,data);
            io.Fonts.SetTexID(page, textureId);
        }
    }
    private static ulong Load(string art)
    {
        if (Art.TryGetValue(art,out ulong key)) return key;
        using var s = typeof(Render).Assembly.GetManifestResourceStream("Starry." + art + ".png")
            ?? throw new Exception("Missing art " + art);
        using var img = new Bitmap(s);
        var locked = img.LockBits(new(0,0,img.Width,img.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        uint[] data = new uint[img.Width*img.Height];
        for(int y=0;y<img.Height;y++)
        {
            uint* row = (uint*)((byte*)locked.Scan0 + y * locked.Stride);
            for(int x=0;x<img.Width;x++) data[y*img.Width+x]=Swap(row[x]);
        }
        img.UnlockBits(locked);
        Art[art] = key = 100UL+(ulong)Art.Count;
        Textures[key] = new(img.Width,img.Height,data);
        return key;
    }
    private static uint Swap(uint c) => (c&0xff00ff00u)|((c&255u)<<16)|((c>>16)&255u);
    private static Vector4 Color(uint c)=>new(c&255u, (c>>8)&255u, (c>>16)&255u,c>>24);
    public static void Image(string art,Vector2 min,Vector2 max,uint color,Vector2 uvMin,Vector2 uvMax, GuidePixels.Grid grid)
    {
        if (!ImGui.IsRectVisible(min,max)) return;
        Seen.Add(art);
        if (!PixelsAtSize.Draw(art, min, max, color, uvMin, grid))
            ImGui.GetWindowDrawList().AddImage(Load(art),min,max,uvMin,uvMax,color);
    }
    // Inspect the submitted glyph, including stroke thickness, independently of
    // the invisible hit box. Coordinates are in screen pixels after DPI rounding.
    public static (Vector2 Min, Vector2 Max) WindowInk(Vector2 at, Vector2 size)
    {
        Vector2 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
        ImDrawData* data = ImGui.GetDrawData();
        for (int l = 0; l < data->CmdListsCount; l++)
        {
            var vertices = data->CmdLists[l]->VtxBuffer;
            for (int i = 0; i < vertices.Size; i++)
            {
                var v = vertices[i];
                var p = v.Pos;
                if (v.Col != 0xFFDFF5FF || p.X < at.X || p.Y < at.Y ||
                    p.X > at.X + size.X || p.Y > at.Y + size.Y) continue;
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
        }
        return (min, max);
    }

    public static void Capture(string path,int width,int height, int left = 0, int topY = 0)
    {
        ImDrawData* dd = ImGui.GetDrawData();
        var offset = new Vector2(left, topY);
        var frame = new uint[width*height];
        Array.Fill(frame,0xff16200du);
        for(int l=0;l<dd->CmdListsCount;l++)
        {
            ImDrawList* list = dd->CmdLists[l];
            for(int n=0;n<list->CmdBuffer.Size;n++)
            {
                var cmd=list->CmdBuffer[n];
                if(cmd.ElemCount==0) continue;
                if (!Textures.TryGetValue(cmd.TextureId.Handle, out var texture))
                    throw new Exception($"Missing texture {cmd.TextureId.Handle} at {path} list {l} cmd {n} size {cmd.ElemCount} clip {cmd.ClipRect} vtx {list->VtxBuffer.Size} atlas {ImGui.GetIO().Fonts.Textures.Size}");
                var clip = cmd.ClipRect - new Vector4(left, topY, left, topY);
                for(int idx=(int)cmd.IdxOffset;idx<cmd.IdxOffset+cmd.ElemCount;idx+=3)
                {
                    ImDrawVert a=list->VtxBuffer[(int)cmd.VtxOffset+list->IdxBuffer[idx]];
                    ImDrawVert b=list->VtxBuffer[(int)cmd.VtxOffset+list->IdxBuffer[idx+1]];
                    ImDrawVert c=list->VtxBuffer[(int)cmd.VtxOffset+list->IdxBuffer[idx+2]];
                    a.Pos -= offset; b.Pos -= offset; c.Pos -= offset;
                    var u=b.Pos-a.Pos;var v=c.Pos-a.Pos;
                    var det=u.X*v.Y-u.Y*v.X;
                    if(Math.Abs(det)<1e-6) continue;
                    var p0 = Vector2.Max(Vector2.Max(Vector2.Zero,new(clip.X,clip.Y)),Vector2.Min(a.Pos,Vector2.Min(b.Pos,c.Pos)));
                    var p1 = Vector2.Min(Vector2.Min(new(width,height),new(clip.Z,clip.W)),Vector2.Max(a.Pos,Vector2.Max(b.Pos,c.Pos)));
                    var ca=Color(a.Col);var cb=Color(b.Col);var cc=Color(c.Col);
                    // The GPU shades a pixel on the diagonal shared by two triangles
                    // exactly once. Blending both would brighten translucent sparks.
                    bool Exclude(Vector2 edge)
                    {
                        if (det < 0) edge = -edge;
                        return edge.Y > 0 || (edge.Y == 0 && edge.X < 0);
                    }
                    bool skipI = Exclude(-v), skipJ = Exclude(u), skipK = Exclude(v - u);
                    for(int y=(int)p0.Y;y<(int)Math.Ceiling(p1.Y);y++)
                    for(int x=(int)p0.X;x<(int)Math.Ceiling(p1.X);x++)
                    {
                        var d=new Vector2(x+.5f,y+.5f)-a.Pos;
                        float i=(d.X*v.Y-d.Y*v.X)/det, j=(u.X*d.Y-u.Y*d.X)/det, k=1-i-j;
                        if (i<0 || j<0 || k<0 || (i==0 && skipI) || (j==0 && skipJ) || (k==0 && skipK)) continue;
                        var st=(a.Uv*k+b.Uv*i+c.Uv*j)*new Vector2(texture.Width,texture.Height)-new Vector2(.5f);
                        float sx=Math.Clamp(st.X,0,texture.Width-1),sy=Math.Clamp(st.Y,0,texture.Height-1);
                        int tx=(int)sx,ty=(int)sy,rx=Math.Min(tx+1,texture.Width-1),ry=Math.Min(ty+1,texture.Height-1);
                        var t=texture.Data;
                        var top=Vector4.Lerp(Color(t[ty*texture.Width+tx]),Color(t[ty*texture.Width+rx]),sx-tx);
                        var bot=Vector4.Lerp(Color(t[ry*texture.Width+tx]),Color(t[ry*texture.Width+rx]),sx-tx);
                        var color=(ca*k+cb*i+cc*j)*Vector4.Lerp(top,bot,sy-ty)/255f;
                        if(color.W<.5f) continue;
                        int z=y*width+x;
                        var q=Vector4.Lerp(Color(frame[z]),color,Math.Min(color.W/255f,1f));
                        frame[z]=0xff000000u|(uint)(q.X+.5f)|((uint)(q.Y+.5f)<<8)|((uint)(q.Z+.5f)<<16);
                    }
                }
            }
        }
        using var bmp=new Bitmap(width,height,PixelFormat.Format32bppArgb);
        var target=bmp.LockBits(new(0,0,width,height),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);
        for(int y=0;y<height;y++)
        {
            uint* row = (uint*)((byte*)target.Scan0 + y * target.Stride);
            for(int x=0;x<width;x++) row[x]=Swap(frame[y*width+x]);
        }
        bmp.UnlockBits(target);
        bmp.Save(path,ImageFormat.Png);
    }
}
