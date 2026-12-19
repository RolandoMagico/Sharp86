using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>ddraw.dll: state of the COM objects (device, surface, palette, clipper).</content>
public static partial class Ddraw
{
    public static DirectDraw? Current;

    public static DirectDraw? Draw(uint self) => E.Com.Get<DirectDraw>(self);

    public static Surface? Surf(uint self) => E.Com.Get<Surface>(self);

    public static Palette? Pal(uint self) => E.Com.Get<Palette>(self);

    public static Clipper? Clip(uint self) => E.Com.Get<Clipper>(self);

    /// <summary>Interface version of a guest pointer: 1, 2, 3, 4 or 7.</summary>
    public static int VersionOf(uint self)
    {
        string? n = E.Com.InterfaceOf(self);
        if (n == null)
        {
            return 1;
        }

        char last = n[^1];
        return char.IsAsciiDigit(last) ? last - '0' : 1;
    }

    /// <summary>The surface interface that matches a DirectDraw interface (IDirectDraw4 creates IDirectDrawSurface4, …).</summary>
    public static string SurfaceInterfaceFor(uint ddSelf) => VersionOf(ddSelf) switch { 7 => "IDirectDrawSurface7", 4 => "IDirectDrawSurface4", _ => "IDirectDrawSurface" };

    public static uint Expose(Surface s, int version)
    {
        s.RefCount++;
        return E.Com.Expose(s, SurfaceInterface(version));
    }

    private static string SurfaceInterface(int version) => version switch { 7 => "IDirectDrawSurface7", 4 => "IDirectDrawSurface4", 3 => "IDirectDrawSurface3", 2 => "IDirectDrawSurface2", _ => "IDirectDrawSurface" };

    public sealed class DirectDraw : ComObject
    {
        public uint CoopHwnd;
        public uint CoopFlags;
        public Surface? Primary;
        public bool ModeChanged;

        public bool Exclusive => (this.CoopFlags & DDSCL_EXCLUSIVE) != 0;

        public override string? InterfaceFor(Guid iid) => DrawInterfaces.FirstOrDefault(i => i.Iid == iid)?.Name;

        public override void OnFinalRelease()
        {
            if (this.ModeChanged)
            {
                User32.SetScreenMode(1920, 1080, 32);
            }

            if (Current == this)
            {
                Current = null;
            }

            Trace("DirectDraw object released");
        }
    }

    public sealed class Surface : ComObject
    {
        public readonly List<Surface> Attached = [];

        public required DirectDraw Owner;
        public int Width;
        public int Height;
        public int Bpp;
        public int Pitch;
        public uint Memory;
        public uint Caps;
        public uint PfFlags;
        public uint MaskR;
        public uint MaskG;
        public uint MaskB;
        public uint MaskA;
        public bool OwnsMemory = true;
        public Surface? Next;         // flipping chain: front -> back -> … (GetAttachedSurface(BACKBUFFER))
        public Surface? ChainFront;   // the front buffer of the chain this surface belongs to

        public Ddraw.Palette? Palette;
        public Ddraw.Clipper? Clipper;
        public uint SrcKeyLow;
        public uint SrcKeyHigh;
        public uint DestKeyLow;
        public uint DestKeyHigh;
        public bool HasSrcKey;
        public bool HasDestKey;
        public int LockCount;
        public uint Dc;
        public uint Uniqueness = 1;

        public bool IsPrimary => (this.Caps & DDSCAPS_PRIMARYSURFACE) != 0;

        public bool IsVisible => this.IsPrimary || ((this.Caps & DDSCAPS_FRONTBUFFER) != 0 && this.ChainFront == this);

        public override string? InterfaceFor(Guid iid) => SurfaceInterfaces.FirstOrDefault(i => i.Iid == iid)?.Name;

        public override void OnFinalRelease()
        {
            if (this.Owner.Primary == this)
            {
                this.Owner.Primary = null;
            }

            for (var s = this.Next; s != null && s != this; s = s.Next)
            {
                s.FreeMemory();
            }

            this.FreeMemory();
            Trace($"surface {this.Width}x{this.Height}x{this.Bpp} released");
        }

        public void FreeMemory()
        {
            if (this.Dc != 0)
            {
                E.Handles.Close(this.Dc);
                this.Dc = 0;
            }

            if (this.OwnsMemory && this.Memory != 0)
            {
                E.Space.Release(this.Memory);
            }

            this.Memory = 0;
        }

        public uint Address(int x, int y) => this.Memory + (uint)((y * this.Pitch) + (x * (this.Bpp / 8)));
    }

    public sealed class Palette : ComObject
    {
        public readonly uint[] Entries = new uint[256]; // PALETTEENTRY as 0xFFBBGGRR (peRed, peGreen, peBlue, peFlags)

        public uint Caps;

        public override string? InterfaceFor(Guid iid) => iid == IDirectDrawPalette.Iid ? "IDirectDrawPalette" : null;
    }

    public sealed class Clipper : ComObject
    {
        public uint Hwnd;
        public Gdi32.GdiRect[]? ClipList;

        public override string? InterfaceFor(Guid iid) => iid == IDirectDrawClipper.Iid ? "IDirectDrawClipper" : null;
    }
}
