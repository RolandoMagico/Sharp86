using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>ddraw.dll: the IDirectDrawClipper interface.</summary>
public static partial class Ddraw
{
    /// <summary>Returns the clip list (the window's client area in screen coordinates).</summary>
    [ComMethod("IDirectDrawClipper", "GetClipList")]
    public static uint IDirectDrawClipper_GetClipList(uint self, uint rect, uint rgnData, uint pSize)
    {
        var c = Clip(self);
        if (c == null || pSize == 0)
        {
            return DDERR_INVALIDPARAMS;
        }

        Gdi32.GdiRect[] rects;
        if (c.ClipList != null)
        {
            rects = c.ClipList;
        }
        else if (User32.Win(c.Hwnd) is { } w)
        {
            var (x, y) = User32.ClientOrigin(w);
            rects = [new(x, y, x + w.ClientWidth, y + w.ClientHeight)];
        }
        else
        {
            return DDERR_NOCLIPLIST;
        }

        if (rect != 0)
        {
            var lim = Gdi32.ReadRect(rect);
            rects = rects.Select(r => r.Intersect(lim)).Where(r => !r.IsEmpty).ToArray();
        }

        uint size = 32 + ((uint)rects.Length * 16);
        if (rgnData == 0)
        {
            M.Write32(pSize, size);
            return DD_OK;
        }

        if (M.Read32(pSize) < size)
        {
            M.Write32(pSize, size);
            return 0x887600B5;
        } // DDERR_REGIONTOOSMALL

        // RGNDATAHEADER: dwSize, iType (RDH_RECTANGLES), nCount, nRgnSize, rcBound
        M.Write32(rgnData, 32);
        M.Write32(rgnData + 4, 1);
        M.Write32(rgnData + 8, (uint)rects.Length);
        M.Write32(rgnData + 12, (uint)rects.Length * 16);
        var bound = rects.Length == 0 ? default : new Gdi32.GdiRect(rects.Min(r => r.Left), rects.Min(r => r.Top), rects.Max(r => r.Right), rects.Max(r => r.Bottom));
        Gdi32.WriteRect(rgnData + 16, bound);
        for (int i = 0; i < rects.Length; i++)
        {
            Gdi32.WriteRect(rgnData + 32 + ((uint)i * 16), rects[i]);
        }

        return DD_OK;
    }

    /// <summary>Returns the window the clipper follows.</summary>
    [ComMethod("IDirectDrawClipper", "GetHWnd")]
    public static uint IDirectDrawClipper_GetHWnd(uint self, uint pHwnd)
    {
        if (pHwnd != 0)
        {
            M.Write32(pHwnd, Clip(self)?.Hwnd ?? 0);
        }

        return DD_OK;
    }

    /// <summary>Initializes a clipper (already initialized).</summary>
    [ComMethod("IDirectDrawClipper", "Initialize")]
    public static uint IDirectDrawClipper_Initialize(uint self, uint dd, uint flags) => DDERR_ALREADYINITIALIZED;

    /// <summary>Reports whether the clip list changed.</summary>
    [ComMethod("IDirectDrawClipper", "IsClipListChanged")]
    public static uint IDirectDrawClipper_IsClipListChanged(uint self, uint pChanged)
    {
        if (pChanged != 0)
        {
            M.Write32(pChanged, 0);
        }

        return DD_OK;
    }

    /// <summary>Sets an explicit clip list (RGNDATA).</summary>
    [ComMethod("IDirectDrawClipper", "SetClipList")]
    public static uint IDirectDrawClipper_SetClipList(uint self, uint rgnData, uint flags)
    {
        var c = Clip(self);
        if (c == null)
        {
            return DDERR_INVALIDOBJECT;
        }

        if (c.Hwnd != 0)
        {
            return 0x887600D1; // DDERR_CLIPPERISUSINGHWND
        }

        if (rgnData == 0)
        {
            c.ClipList = null;
            return DD_OK;
        }

        uint n = M.Read32(rgnData + 8);
        c.ClipList = Enumerable.Range(0, (int)n).Select(i => Gdi32.ReadRect(rgnData + 32 + ((uint)i * 16))).ToArray();
        return DD_OK;
    }

    /// <summary>Makes the clipper follow a window's client area.</summary>
    [ComMethod("IDirectDrawClipper", "SetHWnd")]
    public static uint IDirectDrawClipper_SetHWnd(uint self, uint flags, uint hwnd)
    {
        var c = Clip(self);
        if (c == null)
        {
            return DDERR_INVALIDOBJECT;
        }

        c.Hwnd = hwnd;
        c.ClipList = null;
        return DD_OK;
    }
}
