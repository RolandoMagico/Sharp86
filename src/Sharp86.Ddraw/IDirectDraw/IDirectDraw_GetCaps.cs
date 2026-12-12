using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Returns the capabilities of the (software) driver: blits, stretching, colour fills, colour keys, palettes.</summary>
[Dll(Dll), ComMethod("IDirectDraw", "GetCaps"), ComMethod("IDirectDraw2", "GetCaps"), ComMethod("IDirectDraw4", "GetCaps"), ComMethod("IDirectDraw7", "GetCaps")]
public static class IDirectDraw_GetCaps
{
    public static uint Call(uint self, uint driverCaps, uint helCaps)
    {
        // DDCAPS: dwSize, dwCaps, dwCaps2, dwCKeyCaps, dwFXCaps, dwFXAlphaCaps, dwPalCaps, … dwVidMemTotal (60), dwVidMemFree (64)
        foreach (uint caps in new[] { driverCaps, helCaps })
        {
            if (caps == 0) continue;
            uint size = Math.Clamp(M.Read32(caps), 4u, 380u);
            M.Fill(caps + 4, 0, size - 4);
            M.Write32(caps + 4, 0x40 | 0x200 | 0x400000 | 0x4000000 | 0x8000000); // BLT, BLTSTRETCH, COLORKEY, BLTCOLORFILL, PALETTE
            M.Write32(caps + 12, 0x200 | 0x2);                                     // CKEY_SRCBLT, CKEY_DESTBLT
            M.Write32(caps + 24, DDPCAPS_8BIT | DDPCAPS_PRIMARYSURFACE);
            if (size >= 68) { M.Write32(caps + 60, 256u << 20); M.Write32(caps + 64, 200u << 20); }
        }
        return DD_OK;
    }
}
