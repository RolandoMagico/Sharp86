using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Calls a callback for every display mode (8, 16 and 32 bit; 320x200 to 1920x1080).</summary>
[Dll(Dll), ComMethod("IDirectDraw", "EnumDisplayModes"), ComMethod("IDirectDraw2", "EnumDisplayModes"), ComMethod("IDirectDraw4", "EnumDisplayModes"), ComMethod("IDirectDraw7", "EnumDisplayModes")]
public static class IDirectDraw_EnumDisplayModes
{
    public static uint Call(uint self, uint flags, uint desc, uint context, uint callback)
    {
        if (callback == 0) return DDERR_INVALIDPARAMS;
        bool v2 = VersionOf(self) >= 4;
        int fw = 0, fh = 0, fbpp = 0;
        if (desc != 0)
        {
            uint f = M.Read32(desc + 4);
            if ((f & DDSD_WIDTH) != 0) fw = (int)M.Read32(desc + 12);
            if ((f & DDSD_HEIGHT) != 0) fh = (int)M.Read32(desc + 8);
            if ((f & DDSD_PIXELFORMAT) != 0) fbpp = (int)M.Read32(desc + 72 + 12);
        }
        uint d = E.ProcessHeap.Alloc(124, true);
        try
        {
            foreach (var (w, h, bpp) in U32.DisplayModes())
            {
                if ((fw != 0 && w != fw) || (fh != 0 && h != fh) || (fbpp != 0 && bpp != fbpp)) continue;
                WriteModeDesc(d, v2, w, h, bpp);
                if (E.CallGuest(callback, d, context) == 0) break; // DDENUMRET_CANCEL
            }
        }
        finally { E.ProcessHeap.Free(d); }
        return DD_OK;
    }
}
