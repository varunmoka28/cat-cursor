using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;

/// A picture in memory that both the GPU copy and GDI+ can write to. Premultiplied, top row first.
sealed class Surface : IDisposable
{
    public readonly int w, h; public readonly IntPtr bits, dc; public readonly Bitmap bmp;
    readonly IntPtr dib, old;
    public Surface(int w, int h)
    {
        this.w = w; this.h = h; dc = Native.CreateCompatibleDC(IntPtr.Zero);
        var bi = new Native.BITMAPINFO { size = 40, w = w, h = -h, planes = 1, bpp = 32 };
        dib = Native.CreateDIBSection(dc, ref bi, 0, out bits, IntPtr.Zero, 0);
        if (dib == IntPtr.Zero) throw new InvalidOperationException("Windows could not make a picture of " + w + " x " + h);
        old = Native.SelectObject(dc, dib); bmp = new Bitmap(w, h, w * 4, PixelFormat.Format32bppPArgb, bits);
    }
    public unsafe void Clear() { var p = (uint*)bits; for (int i = 0; i < w * h; i++) p[i] = 0; }
    public void Dispose() { bmp.Dispose(); Native.SelectObject(dc, old); Native.DeleteObject(dib); Native.DeleteDC(dc); }
}

/// Draws the cat with Direct3D 11, which every Windows 10 and 11 has. Without a graphics card it falls back to the processor.
sealed unsafe class Renderer
{
    static Renderer shared; static readonly object gate = new object();
    public static Renderer Shared { get { lock (gate) return shared ?? (shared = new Renderer()); } }
    public bool Software { get; private set; }

    /// What to draw with: the name of a graphics card, Processor, or "" for the one Windows prefers. A card that is gone counts as "".
    public const string Processor = "cpu"; static volatile string choice = "";
    public static void Choose(string card)
    {
        Renderer r; lock (gate) { card = card ?? ""; if (card == choice) return; choice = card; r = shared; }
        if (r != null) lock (r) r.Reset();
    }
    /// The graphics cards of this computer. Windows lists one several times when it has more than one kind of screen, so they go by name.
    public static List<string> Cards() { var l = new List<string>(); Look((name, card) => { if (!l.Contains(name)) l.Add(name); return false; }); return l; }
    /// Shows every card to `stop`, until it says true.
    static void Look(Func<string, IntPtr, bool> stop)
    {
        var id = new Guid("770aae78-f26f-4dba-a829-253c83d1b387"); if (CreateDXGIFactory1(ref id, out var all) < 0) return;
        try
        {
            byte* d = stackalloc byte[320];         // DXGI_ADAPTER_DESC1: the name, the maker, the device, ..., and whether it is only software. A computer without a card has one by Microsoft that doesn't say so
            for (uint i = 0; ; i++)
            {
                IntPtr card; if (((delegate* unmanaged[Stdcall]<IntPtr, uint, IntPtr*, int>)Fn(all, 12))(all, i, &card) < 0) return;
                try { if (((delegate* unmanaged[Stdcall]<IntPtr, byte*, int>)Fn(card, 10))(card, d) >= 0 && (*(int*)(d + 304) & 2) == 0 && !(*(int*)(d + 256) == 0x1414 && *(int*)(d + 260) == 0x8C) && stop(new string((char*)d, 0, 128).Split('\0')[0].Trim(), card)) return; } finally { Marshal.Release(card); }
            }
        }
        finally { Marshal.Release(all); }
    }

    IntPtr dev, ctx, vs, ps, edges, plain, cbU, cbP, sparkVs, sparkPs, cbView, cbSparks, blend; Target glow, cat;
    sealed class Target { public int w, h; public IntPtr tex, rtv, staging, first, firstRtv, firstView; }      // first: the round before the edges are smoothed

    [StructLayout(LayoutKind.Sequential)] struct Tex2D { public int w, h, mips, array, format, sampleCount, sampleQuality, usage, bind, cpu, misc; }
    [StructLayout(LayoutKind.Sequential)] struct Buf { public int size, usage, bind, cpu, misc, stride; }
    [StructLayout(LayoutKind.Sequential)] struct Mapped { public IntPtr data; public int row, depth; }
    [StructLayout(LayoutKind.Sequential)] struct Box { public int left, top, front, right, bottom, back; }
    [StructLayout(LayoutKind.Sequential)] struct Viewport { public float x, y, w, h, min, max; }

    [DllImport("d3d11.dll")] static extern int D3D11CreateDevice(IntPtr adapter, int type, IntPtr sw, uint flags, IntPtr levels, uint nLevels, uint sdk, out IntPtr dev, out int level, out IntPtr ctx);

    [DllImport("dxgi.dll")] static extern int CreateDXGIFactory1(ref Guid id, out IntPtr factory);

    static void* Fn(IntPtr o, int i) => (*(void***)o)[i];
    static void Ok(int hr, string what) { if (hr < 0) throw new InvalidOperationException(what + " failed (0x" + hr.ToString("X8") + ")"); }
    static void Release(ref IntPtr p) { if (p != IntPtr.Zero) { Marshal.Release(p); p = IntPtr.Zero; } }

    Renderer() { Create(); }
    void Create()
    {
        // 0 = the card that is given, 1 = the card Windows prefers, 5 = WARP, Windows' own software renderer
        string want = choice; int hr = -1;
        if (want != "" && want != Processor) Look((name, card) => name == want && (hr = D3D11CreateDevice(card, 0, IntPtr.Zero, 0x20, IntPtr.Zero, 0, 7, out dev, out _, out ctx)) >= 0);
        if (hr < 0 && want != Processor) hr = D3D11CreateDevice(IntPtr.Zero, 1, IntPtr.Zero, 0x20, IntPtr.Zero, 0, 7, out dev, out _, out ctx);
        Software = hr < 0;
        if (hr < 0) Ok(D3D11CreateDevice(IntPtr.Zero, 5, IntPtr.Zero, 0x20, IntPtr.Zero, 0, 7, out dev, out _, out ctx), "Starting Direct3D 11");
        cbU = Buffer(sizeof(Uniforms)); cbP = Buffer(sizeof(Prim) * Rig.Most); cbView = Buffer(sizeof(V4)); cbSparks = Buffer(sizeof(Spark) * Batch);
        Shaders("cat", out vs, out plain, "plain-fs"); Shaders("sparks", out sparkVs, out sparkPs);      // the large pair for special coats and outfits is made when somebody wears one
        // Colours are premultiplied: new + old * (1 - new alpha)
        int* d = stackalloc int[2 + 8 * 8]; for (int i = 0; i < 8; i++) { int* t = d + 2 + i * 8; t[0] = i == 0 ? 1 : 0; t[1] = t[4] = 2; t[2] = t[5] = 6; t[3] = t[6] = 1; t[7] = 15; }
        d[0] = d[1] = 0; IntPtr p; Ok(((delegate* unmanaged[Stdcall]<IntPtr, int*, IntPtr*, int>)Fn(dev, 20))(dev, d, &p), "Blending"); blend = p;
    }
    /// The .hlsl files are compiled while the app is built (see CatCursor.csproj), so starting is quick.
    void Shaders(string name, out IntPtr vertex, out IntPtr pixel, string other = null)
    {
        byte[] a = Code(name + "-vs"); IntPtr s;
        fixed (byte* p = a) Ok(((delegate* unmanaged[Stdcall]<IntPtr, byte*, IntPtr, IntPtr, IntPtr*, int>)Fn(dev, 12))(dev, p, (IntPtr)a.Length, IntPtr.Zero, &s), "Vertex shader"); vertex = s; pixel = Pixel(other ?? name + "-fs");
    }
    IntPtr Pixel(string name) { byte[] b = Code(name); IntPtr s; fixed (byte* p = b) Ok(((delegate* unmanaged[Stdcall]<IntPtr, byte*, IntPtr, IntPtr, IntPtr*, int>)Fn(dev, 15))(dev, p, (IntPtr)b.Length, IntPtr.Zero, &s), "Pixel shader"); return s; }
    static byte[] Code(string name) { using (var r = Assembly.GetExecutingAssembly().GetManifestResourceStream(name)) using (var m = new MemoryStream()) { r.CopyTo(m); return m.ToArray(); } }
    void Reset()        // the graphics driver was updated or crashed: start over
    {
        if (cat != null) { Free(cat); cat = null; } if (glow != null) { Free(glow); glow = null; }
        Release(ref sparkVs); Release(ref sparkPs); Release(ref cbView); Release(ref cbSparks); Release(ref blend); Release(ref cbU); Release(ref cbP); Release(ref vs); Release(ref plain); Release(ref ps); Release(ref edges); Release(ref ctx); Release(ref dev); Create();
    }
    IntPtr Buffer(int size)
    {
        var d = new Buf { size = (size + 15) / 16 * 16, bind = 4 }; IntPtr p;
        Ok(((delegate* unmanaged[Stdcall]<IntPtr, Buf*, IntPtr, IntPtr*, int>)Fn(dev, 3))(dev, &d, IntPtr.Zero, &p), "Buffer"); return p;
    }
    static void Free(Target t) { Release(ref t.rtv); Release(ref t.tex); Release(ref t.staging); Release(ref t.firstRtv); Release(ref t.firstView); Release(ref t.first); }
    /// One picture for every size, which only grows. The cat shrinks a little whenever a menu opens, and a new picture for each of those frames made the
    /// graphics driver set aside more and more memory, which it never gives back. There is room for one pixel more, see Try.
    Target For(int w, int h)
    {
        if (cat != null && cat.w > w && cat.h > h) return cat;
        int cw = Math.Max(w / 256 * 256 + 256, cat?.w ?? 0), ch = Math.Max(h / 256 * 256 + 256, cat?.h ?? 0); if (cat != null) { Free(cat); cat = null; }
        return cat = Make(cw, ch, true);
    }
    Target Make(int w, int h, bool twice = false)
    {
        var t = new Target { w = w, h = h }; IntPtr p;
        try
        {
            var make = (delegate* unmanaged[Stdcall]<IntPtr, Tex2D*, IntPtr, IntPtr*, int>)Fn(dev, 5);
            var d = new Tex2D { w = w, h = h, mips = 1, array = 1, format = 87, sampleCount = 1, bind = 0x20 };       // BGRA, render target
            Ok(make(dev, &d, IntPtr.Zero, &p), "Texture"); t.tex = p;
            d.usage = 3; d.bind = 0; d.cpu = 0x20000;                                                                  // staging, readable
            Ok(make(dev, &d, IntPtr.Zero, &p), "Readback texture"); t.staging = p;
            Ok(((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr, IntPtr*, int>)Fn(dev, 9))(dev, t.tex, IntPtr.Zero, &p), "Render target"); t.rtv = p;
            if (!twice) return t;
            d.usage = 0; d.bind = 0x20 | 0x8; d.cpu = 0; Ok(make(dev, &d, IntPtr.Zero, &p), "First texture"); t.first = p;                // render target and shader input
            Ok(((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr, IntPtr*, int>)Fn(dev, 9))(dev, t.first, IntPtr.Zero, &p), "First target"); t.firstRtv = p;
            Ok(((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr, IntPtr*, int>)Fn(dev, 7))(dev, t.first, IntPtr.Zero, &p), "First view"); t.firstView = p;
            return t;
        }
        catch (InvalidOperationException) { Free(t); throw; }
    }

    /// Fills the surface with one frame. `ox`, `oy` is the canvas point at the bottom left corner.
    public void Draw(RigFrame f, Surface to, float scale, float ox = 0, float oy = 0)
    {
        lock (this)
        {
            if (!Try(f, to, scale, ox, oy)) { Reset(); if (!Try(f, to, scale, ox, oy)) throw new InvalidOperationException("The graphics driver stopped responding"); }
        }
    }
    bool Try(RigFrame f, Surface to, float scale, float ox, float oy)
    {
        var u = f.u; int n = Math.Min(Rig.Most, f.prims.Count); bool simple = u.p1.x < (int)Pattern.galaxy && u.p3.w < (int)Hat.visor && u.hat.w < (int)Accessory.neon && u.warp.x == 0 && u.warp.y == 0 && u.warp.z == 0 && u.warp.w == 0;
        u.view.x = scale; u.view.y = to.h; u.view.z = n; u.headC.x -= ox; u.headC.y -= oy; u.mid.x -= ox; u.mid.y -= oy;
        Prim* pr = stackalloc Prim[Rig.Most];
        for (int i = 0; i < n; i++)
        {
            var q = f.prims[i];
            q.a.x -= ox; q.a.y -= oy; q.b.x -= ox; q.b.y -= oy; q.sh.x -= ox; q.sh.y -= oy; q.sh.z -= ox; q.sh.w -= oy; pr[i] = q; simple &= q.info.x <= (int)Part.paint;
        }
        if (!simple && ps == IntPtr.Zero) { ps = Pixel("cat-fs"); edges = Pixel("cat-edges"); } 
        Target t; try { t = For(to.w, to.h); } catch (InvalidOperationException) { return false; }
        var update = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint, IntPtr, void*, uint, uint, void>)Fn(ctx, 48);
        update(ctx, cbU, 0, IntPtr.Zero, &u, 0, 0); update(ctx, cbP, 0, IntPtr.Zero, pr, 0, 0);
        IntPtr rtv = simple ? t.rtv : t.firstRtv; IntPtr* cbs = stackalloc IntPtr[2]; cbs[0] = cbU; cbs[1] = cbP;
        var v = new Viewport { w = to.w + 1, h = to.h + 1, max = 1 };        // the second round also looks at the pixel next to the last one
        ((delegate* unmanaged[Stdcall]<IntPtr, uint, IntPtr*, IntPtr, void>)Fn(ctx, 33))(ctx, 1, &rtv, IntPtr.Zero);
        ((delegate* unmanaged[Stdcall]<IntPtr, uint, Viewport*, void>)Fn(ctx, 44))(ctx, 1, &v);
        ((delegate* unmanaged[Stdcall]<IntPtr, int, void>)Fn(ctx, 24))(ctx, 4);
        ((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr, uint, void>)Fn(ctx, 11))(ctx, vs, IntPtr.Zero, 0);
        ((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr, uint, void>)Fn(ctx, 9))(ctx, simple ? plain : ps, IntPtr.Zero, 0);
        ((delegate* unmanaged[Stdcall]<IntPtr, uint, uint, IntPtr*, void>)Fn(ctx, 16))(ctx, 0, 2, cbs);
        ((delegate* unmanaged[Stdcall]<IntPtr, uint, uint, void>)Fn(ctx, 13))(ctx, 3, 0);
        // The second round looks at the first one, and draws again where there are edges.
        if (!simple)
        {
            IntPtr seen = t.firstView, none = IntPtr.Zero; rtv = t.rtv; ((delegate* unmanaged[Stdcall]<IntPtr, uint, IntPtr*, IntPtr, void>)Fn(ctx, 33))(ctx, 1, &rtv, IntPtr.Zero);
            ((delegate* unmanaged[Stdcall]<IntPtr, uint, uint, IntPtr*, void>)Fn(ctx, 8))(ctx, 0, 1, &seen); ((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr, uint, void>)Fn(ctx, 9))(ctx, edges, IntPtr.Zero, 0);
            ((delegate* unmanaged[Stdcall]<IntPtr, uint, uint, void>)Fn(ctx, 13))(ctx, 3, 0); ((delegate* unmanaged[Stdcall]<IntPtr, uint, uint, IntPtr*, void>)Fn(ctx, 8))(ctx, 0, 1, &none);
        }
        var box = new Box { right = to.w, bottom = to.h, back = 1 }; Mapped m;
        ((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint, uint, uint, uint, IntPtr, uint, Box*, void>)Fn(ctx, 46))(ctx, t.staging, 0, 0, 0, 0, t.tex, 0, &box);
        if (((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint, int, uint, Mapped*, int>)Fn(ctx, 14))(ctx, t.staging, 0, 1, 0, &m) < 0) return false;
        for (int y = 0; y < to.h; y++) System.Buffer.MemoryCopy((byte*)m.data + y * m.row, (byte*)to.bits + y * to.w * 4, to.w * 4, to.w * 4);
        ((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint, void>)Fn(ctx, 15))(ctx, t.staging, 0);
        return true;
    }

    const int Batch = 1024;                         // as many as sparks.hlsl has room for
    readonly Spark[] batch = new Spark[Batch];
    /// Fills the top left `w` x `h` pixels of the surface with sparks. `view` is the part of the world they show: x, y, width, height, y up.
    public void Draw(List<Spark> all, Surface to, int w, int h, V4 view)
    {
        lock (this)
        {
            if (!Try(all, to, w, h, view)) { Reset(); if (!Try(all, to, w, h, view)) throw new InvalidOperationException("The graphics driver stopped responding"); }
        }
    }
    /// Lets go of the picture that sparks are drawn on. It is made again when needed.
    public void Forget() { lock (this) if (glow != null) { Free(glow); glow = null; } }
    bool Try(List<Spark> all, Surface to, int w, int h, V4 view)
    {
        // One picture that always has the same size, for the reason told at For. The sparks cover a different area in every frame, up to the whole screen: a big one is drawn piece by piece.
        if (glow == null) try { glow = Make(Piece, Piece); } catch (InvalidOperationException) { return false; }
        for (int y = 0; y < h; y += Piece) for (int x = 0; x < w; x += Piece)
            {
                int pw = Math.Min(Piece, w - x), ph = Math.Min(Piece, h - y); float kx = view.z / w, ky = view.w / h;
                if (!Try(all, to, x, y, pw, ph, new V4(view.x + x * kx, view.y + (h - y - ph) * ky, pw * kx, ph * ky))) return false;
            }
        return true;
    }
    const int Piece = 1024;
    bool Try(List<Spark> all, Surface to, int left, int top, int w, int h, V4 view)
    {
        IntPtr rtv = glow.rtv; var v = new Viewport { w = w, h = h, max = 1 }; float* zero = stackalloc float[4]; zero[0] = zero[1] = zero[2] = zero[3] = 0;
        IntPtr* cbs = stackalloc IntPtr[2]; cbs[0] = cbView; cbs[1] = cbSparks;
        var update = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint, IntPtr, void*, uint, uint, void>)Fn(ctx, 48);
        var mix = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr, uint, void>)Fn(ctx, 35);
        update(ctx, cbView, 0, IntPtr.Zero, &view, 0, 0);
        ((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, float*, void>)Fn(ctx, 50))(ctx, rtv, zero);
        ((delegate* unmanaged[Stdcall]<IntPtr, uint, IntPtr*, IntPtr, void>)Fn(ctx, 33))(ctx, 1, &rtv, IntPtr.Zero);
        ((delegate* unmanaged[Stdcall]<IntPtr, uint, Viewport*, void>)Fn(ctx, 44))(ctx, 1, &v);
        ((delegate* unmanaged[Stdcall]<IntPtr, int, void>)Fn(ctx, 24))(ctx, 5);                                         // triangle strip
        ((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr, uint, void>)Fn(ctx, 11))(ctx, sparkVs, IntPtr.Zero, 0);
        ((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr, uint, void>)Fn(ctx, 9))(ctx, sparkPs, IntPtr.Zero, 0);
        ((delegate* unmanaged[Stdcall]<IntPtr, uint, uint, IntPtr*, void>)Fn(ctx, 7))(ctx, 0, 2, cbs);
        mix(ctx, blend, IntPtr.Zero, 0xFFFFFFFF);
        for (int at = 0; at < all.Count; at += Batch)
        {
            int n = Math.Min(Batch, all.Count - at); all.CopyTo(at, batch, 0, n);
            fixed (Spark* p = batch) update(ctx, cbSparks, 0, IntPtr.Zero, p, 0, 0);
            ((delegate* unmanaged[Stdcall]<IntPtr, uint, uint, uint, uint, void>)Fn(ctx, 21))(ctx, 4, (uint)n, 0, 0);
        }
        mix(ctx, IntPtr.Zero, IntPtr.Zero, 0xFFFFFFFF);                                                                 // the cat is drawn without blending
        var box = new Box { right = w, bottom = h, back = 1 }; Mapped m;
        ((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint, uint, uint, uint, IntPtr, uint, Box*, void>)Fn(ctx, 46))(ctx, glow.staging, 0, 0, 0, 0, glow.tex, 0, &box);
        if (((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint, int, uint, Mapped*, int>)Fn(ctx, 14))(ctx, glow.staging, 0, 1, 0, &m) < 0) return false;
        for (int y = 0; y < h; y++) System.Buffer.MemoryCopy((byte*)m.data + y * m.row, (byte*)to.bits + ((top + y) * to.w + left) * 4, w * 4, w * 4);
        ((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint, void>)Fn(ctx, 15))(ctx, glow.staging, 0);
        return true;
    }
}
