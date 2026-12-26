using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>user32.dll: painting and update regions.</content>
public static partial class User32
{
    /// <summary>Creates or resizes the off-screen surface to the client size, keeping its content.</summary>
    public static void EnsureSurface(Window w)
    {
        int cw = Math.Max(1, w.ClientWidth), ch = Math.Max(1, w.ClientHeight);
        if (w.Surface == null)
        {
            w.Surface = new Gdi32.GdiBitmap { Width = cw, Height = ch, Planes = 1, BitsPerPixel = 32, IsStock = true };
            w.Surface.Handle = E.Handles.Add(w.Surface);
            Array.Fill(w.Surface.EnsurePixels(), 0xFFFFFFFFu);
            return;
        }

        var s = w.Surface;
        if (s.Width == cw && s.Height == ch)
        {
            return;
        }

        var old = s.EnsurePixels();
        var px = new uint[cw * ch];
        Array.Fill(px, 0xFFFFFFFFu);
        for (int y = 0; y < Math.Min(ch, s.Height); y++)
        {
            Array.Copy(old, y * s.Width, px, y * cw, Math.Min(cw, s.Width));
        }

        s.Pixels = px;
        s.Width = cw;
        s.Height = ch;
    }

    // ------------------------------------------------------------------ painting

    public static void Invalidate(Window w, Gdi32.GdiRect? rect, bool erase)
    {
        var client = ClientRect(w);
        var r = rect is { } rr ? rr.Normalized().Intersect(client) : client;
        if (r.IsEmpty)
        {
            return;
        }

        w.Update = w.NeedsPaint && !w.Update.IsEmpty
            ? new Gdi32.GdiRect(Math.Min(w.Update.Left, r.Left), Math.Min(w.Update.Top, r.Top), Math.Max(w.Update.Right, r.Right), Math.Max(w.Update.Bottom, r.Bottom))
            : r;
        w.NeedsPaint = true;
        w.NeedsErase |= erase;

        // Transparent children show what the parent draws below them. A button that is just being drawn by the parent
        // (WM_DRAWITEM) is not drawn again, or a parent that invalidates itself there would never stop painting.
        foreach (var c in w.Children.Where(c => (c.ExStyle & WS_EX_TRANSPARENT) != 0))
        {
            if (r.Intersect(new(c.X, c.Y, c.X + c.Width, c.Y + c.Height)).IsEmpty)
            {
                continue;
            }

            if (c == ownerDrawn)
            {
                c.CopyParentPixels = true;
            }
            else
            {
                Invalidate(c, null, erase);
            }
        }
    }

    public static void Validate(Window w, Gdi32.GdiRect? rect)
    {
        if (rect is { } r)
        {
            r = r.Normalized();
            if (!(r.Left <= w.Update.Left && r.Top <= w.Update.Top && r.Right >= w.Update.Right && r.Bottom >= w.Update.Bottom))
            {
                return;
            }
        }

        w.NeedsPaint = false;
        w.NeedsErase = false;
        w.Update = default;
    }

    /// <summary>Returns a DC that draws into the window's client area (the class's own DC for CS_OWNDC).</summary>
    public static uint GetWindowDcHandle(Window w)
    {
        var ui = Ui;
        bool own = (w.Class.Style & (CS_OWNDC | CS_CLASSDC)) != 0;
        if (own && w.OwnDc != 0)
        {
            return w.OwnDc;
        }

        var dc = new Gdi32.GdiDc();
        Gdi32.State.InitDcDefaults(dc, w.Surface);
        if (w.Font != 0 && E.Handles.Get(w.Font) is Gdi32.GdiFont f)
        {
            dc.S.Font = f;
        }

        dc.Handle = E.Handles.Add(dc);
        ui.WindowDcs[dc.Handle] = w;
        if (own)
        {
            w.OwnDc = dc.Handle;
        }

        return dc.Handle;
    }

    public static int ReleaseDcCore(uint hdc)
    {
        var ui = Ui;
        if (!ui.WindowDcs.TryGetValue(hdc, out var w))
        {
            return hdc == Gdi32.ScreenDcHandle ? 1 : 0;
        }

        if (w.OwnDc == hdc)
        {
            return 1;
        }

        ui.WindowDcs.Remove(hdc);
        E.Handles.Close(hdc);
        return 1;
    }

    /// <summary>BeginPaint: DC for the window, WM_ERASEBKGND if needed, PAINTSTRUCT, and validation.</summary>
    public static uint BeginPaintCore(Window w, uint ps)
    {
        uint hdc = GetWindowDcHandle(w);
        var rc = w.NeedsPaint ? w.Update : default;
        bool erase = w.NeedsErase;
        w.NeedsPaint = false;
        w.NeedsErase = false;
        w.Update = default;
        bool fErase = erase && Send(w, WM_ERASEBKGND, hdc, 0) == 0;
        if (ps != 0)
        {
            M.Fill(ps, 0, 64);
            M.Write32(ps, hdc);
            M.Write32(ps + 4, fErase ? 1u : 0u);
            Gdi32.WriteRect(ps + 8, rc);
        }

        return hdc;
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>Prepares painting: returns a DC, erases the background (WM_ERASEBKGND) and validates the window.</summary>
    [Export]
    public static uint BeginPaint(uint hwnd, uint ps) => Win(hwnd) is { } w ? BeginPaintCore(w, ps) : 0;

    /// <summary>Ends painting and releases the DC from BeginPaint.</summary>
    [Export]
    public static bool EndPaint(uint hwnd, uint ps)
    {
        ReleaseDcCore(M.Read32(ps));
        foreach (var c in Win(hwnd)?.Children.Where(c => c.CopyParentPixels) ?? [])
        {
            c.CopyParentPixels = false;
            CopyFromParent(c);
        }

        return true;
    }

    /// <summary>Excludes the update region from a DC's clipping (SIMPLEREGION).</summary>
    [Export]
    public static int ExcludeUpdateRgn(uint hdc, uint hwnd) => 2;

    /// <summary>Returns a DC that draws into a window's client area (or the screen for NULL).</summary>
    [Export]
    public static uint GetDC(uint hwnd) => hwnd == 0 || hwnd == DesktopHandle ? Gdi32.ScreenDcHandle : Win(hwnd) is { } w ? GetWindowDcHandle(w) : 0;

    /// <summary>Returns a DC for a window (clip region and flags are ignored).</summary>
    [Export]
    public static uint GetDCEx(uint hwnd, uint clip, uint flags) => GetDC(hwnd);

    /// <summary>Returns the bounding rectangle of the update region.</summary>
    [Export]
    public static bool GetUpdateRect(uint hwnd, uint rect, bool erase)
    {
        var w = Win(hwnd);
        if (w == null)
        {
            return false;
        }

        if (rect != 0)
        {
            Gdi32.WriteRect(rect, w.NeedsPaint ? w.Update : default);
        }

        return w.NeedsPaint;
    }

    /// <summary>Returns whether the window has an update region (SIMPLEREGION/NULLREGION).</summary>
    [Export]
    public static int GetUpdateRgn(uint hwnd, uint rgn, bool erase) => Win(hwnd) is { } w ? (w.NeedsPaint ? 2 : 1) : 0;

    /// <summary>Returns a DC for a window (the client area; frames are not drawn headless).</summary>
    [Export]
    public static uint GetWindowDC(uint hwnd) => GetDC(hwnd);

    /// <summary>Adds a rectangle (or the whole client area) to the update region; WM_PAINT follows.</summary>
    [Export]
    public static bool InvalidateRect(uint hwnd, uint rect, bool erase)
    {
        Gdi32.GdiRect? r = rect != 0 ? Gdi32.ReadRect(rect) : null;
        if (hwnd == 0)
        {
            foreach (var w in AllWindows())
            {
                Invalidate(w, null, erase);
            }

            return true;
        }

        var win = Win(hwnd);
        if (win == null)
        {
            return FailB(ERROR_INVALID_WINDOW_HANDLE);
        }

        Invalidate(win, r, erase);
        return true;
    }

    /// <summary>Adds a region to the update region (the whole client area is invalidated).</summary>
    [Export]
    public static bool InvalidateRgn(uint hwnd, uint rgn, bool erase) => InvalidateRect(hwnd, 0, erase);

    /// <summary>Disables drawing in a window (no effect headless).</summary>
    [Export]
    public static bool LockWindowUpdate(uint hwnd) => true;

    /// <summary>Paints the desktop background (no desktop headless).</summary>
    [Export]
    public static bool PaintDesktop(uint hdc) => true;

    /// <summary>Invalidates, validates and/or repaints a window and its children.</summary>
    [Export]
    public static bool RedrawWindow(uint hwnd, uint rect, uint rgn, uint flags)
    {
        const uint RDW_INVALIDATE = 0x1, RDW_ERASE = 0x4, RDW_VALIDATE = 0x8, RDW_ALLCHILDREN = 0x80, RDW_UPDATENOW = 0x100, RDW_ERASENOW = 0x200;
        var list = hwnd == 0 ? AllWindows().ToList() : Win(hwnd) is { } w ? ((flags & RDW_ALLCHILDREN) != 0 ? Tree(w).ToList() : [w]) : [];
        Gdi32.GdiRect? r = rect != 0 ? Gdi32.ReadRect(rect) : null;
        foreach (var x in list)
        {
            if ((flags & RDW_INVALIDATE) != 0)
            {
                Invalidate(x, x.Handle == hwnd ? r : null, (flags & RDW_ERASE) != 0);
            }

            if ((flags & RDW_VALIDATE) != 0)
            {
                Validate(x, null);
            }
        }

        if ((flags & (RDW_UPDATENOW | RDW_ERASENOW)) != 0)
        {
            foreach (var x in list)
            {
                if (x.NeedsPaint && ReallyVisible(x))
                {
                    Send(x, WM_PAINT, 0, 0);
                }
            }
        }

        return true;
    }

    /// <summary>Releases a DC returned by GetDC.</summary>
    [Export]
    public static int ReleaseDC(uint hwnd, uint hdc) => ReleaseDcCore(hdc);

    /// <summary>Scrolls pixels in a DC (not supported; the window is repainted instead).</summary>
    [Export]
    public static bool ScrollDC(uint hdc, int dx, int dy, uint scroll, uint clip, uint rgnUpdate, uint rectUpdate) => true;

    /// <summary>Scrolls a window's client area (it is repainted completely).</summary>
    [Export]
    public static bool ScrollWindow(uint hwnd, int dx, int dy, uint rect, uint clip)
    {
        if (Win(hwnd) is not { } w)
        {
            return false;
        }

        Invalidate(w, null, true);
        return true;
    }

    /// <summary>Scrolls a window's client area (it is repainted completely).</summary>
    [Export]
    public static int ScrollWindowEx(uint hwnd, int dx, int dy, uint rect, uint clip, uint rgnUpdate, uint rectUpdate, uint flags)
    {
        var w = Win(hwnd);
        if (w == null)
        {
            return 0;
        }

        Invalidate(w, null, (flags & 0x4) != 0);
        if (rectUpdate != 0)
        {
            Gdi32.WriteRect(rectUpdate, ClientRect(w));
        }

        return 2;
    }

    /// <summary>Sends WM_PAINT immediately if the window has an update region.</summary>
    [Export]
    public static bool UpdateWindow(uint hwnd)
    {
        var w = Win(hwnd);
        if (w == null)
        {
            return FailB(ERROR_INVALID_WINDOW_HANDLE);
        }

        if (w.NeedsPaint && ReallyVisible(w))
        {
            Send(w, WM_PAINT, 0, 0);
        }

        return true;
    }

    /// <summary>Removes a rectangle (or everything) from the update region.</summary>
    [Export]
    public static bool ValidateRect(uint hwnd, uint rect)
    {
        var w = Win(hwnd);
        if (w == null)
        {
            return FailB(ERROR_INVALID_WINDOW_HANDLE);
        }

        Validate(w, rect != 0 ? Gdi32.ReadRect(rect) : null);
        return true;
    }

    /// <summary>Removes a region from the update region (everything is validated).</summary>
    [Export]
    public static bool ValidateRgn(uint hwnd, uint rgn) => ValidateRect(hwnd, 0);

    /// <summary>Returns the window a DC belongs to.</summary>
    [Export]
    public static uint WindowFromDC(uint hdc) => Ui.WindowDcs.TryGetValue(hdc, out var w) ? w.Handle : 0;
}
