using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>
/// user32.dll: connection to the host display: the visible windows are composed into one frame
/// (like the screen would show them) and presented at up to 60 frames per second.
/// </summary>
public static partial class User32
{
    static Gdi32.GdiBitmap? _canvas;
    static uint _canvasDc;

    /// <summary>The window the frame is built around: the first visible top-level window without owner.</summary>
    public static Window? MainWindow() =>
        Ui.TopLevel.FirstOrDefault(t => t.Visible && t.Owner == 0) ?? Ui.TopLevel.FirstOrDefault(t => t.Visible);

    /// <summary>
    /// Composes what the screen shows in the area of the main window: all visible top-level windows that overlap it,
    /// bottom to top (so dialogs appear over their owner), each with frame, caption, menu bar, client area and children.
    /// Returns the frame and the screen position of its top-left pixel.
    /// </summary>
    public static (Gdi32.GdiBitmap frame, int x, int y, string title)? ComposeScreen()
    {
        var main = MainWindow();
        if (main == null)
        {
            return null;
        }

        RaiseBeforeScreenshot(); // e.g. DirectDraw copies its primary surface into the window
        var (mx, my) = WindowOrigin(main);
        int W = Math.Max(1, main.Width), H = Math.Max(1, main.Height);
        if (_canvas == null || _canvas.Width != W || _canvas.Height != H)
        {
            if (_canvasDc != 0)
            {
                E.Handles.Close(_canvasDc);
                _canvasDc = 0;
            }
            if (_canvas != null)
            {
                E.Handles.Close(_canvas.Handle);
            }

            _canvas = new Gdi32.GdiBitmap { Width = W, Height = H, BitsPerPixel = 32, IsStock = true };
            _canvas.Handle = E.Handles.Add(_canvas);
            var dc = new Gdi32.GdiDc();
            Gdi32.State.InitDcDefaults(dc, _canvas);
            dc.Handle = _canvasDc = E.Handles.Add(dc);
        }
        // a DirectDraw fullscreen window covers the whole frame; otherwise start with a black screen
        if (!main.ExclusiveFullscreen || main.Insets.l != 0 || main.Insets.t != 0)
        {
            Array.Fill(_canvas.EnsurePixels(), 0xFF000000u);
        }
        else
        {
            _canvas.EnsurePixels();
        }

        foreach (var t in Enumerable.Reverse(Ui.TopLevel).ToArray())
        {
            if (!t.Visible)
            {
                continue;
            }

            var (tx, ty) = WindowOrigin(t);
            if (tx >= mx + W || ty >= my + H || tx + t.Width <= mx || ty + t.Height <= my)
            {
                continue;
            }

            DrawWindowFrame(t, tx - mx, ty - my);
        }
        return (_canvas, mx, my, main.Text);
    }

    /// <summary>Draws a top-level window (non-client area and contents) into the canvas at (x, y).</summary>
    static void DrawWindowFrame(Window w, int x, int y)
    {
        var dc = Gdi32.GetDc(_canvasDc)!;
        var ins = w.Insets;
        bool caption = (w.Style & WS_CAPTION) == WS_CAPTION;
        if (ins.l > 0 || ins.t > 0)
        {
            FillColor(_canvasDc, new(x, y, x + w.Width, y + w.Height), COLOR_ACTIVEBORDER);
            if (caption)
            {
                bool active = Ui.Active == w.Handle;
                FillColor(_canvasDc, new(x, y, x + w.Width, y + ins.l + 23), active ? COLOR_ACTIVECAPTION : 3);
                dc.S.BkMode = Gdi32.TRANSPARENT;
                dc.S.TextColor = SysColors[COLOR_CAPTIONTEXT];
                Gdi32.DrawExtTextOut(dc, x + ins.l + 6, y + ins.l + 3, 0, 0, w.Text, 0);
            }
            if (w.Menu != 0 && !w.IsChildWindow && E.Handles.Get(w.Menu) is MenuObject menu)
            {
                int top = y + ins.t - 20;
                FillColor(_canvasDc, new(x + ins.l, top, x + w.Width - ins.r, y + ins.t), COLOR_MENU);
                dc.S.BkMode = Gdi32.TRANSPARENT;
                dc.S.TextColor = 0;
                int mx = x + ins.l + 8;
                foreach (var item in menu.Items.Where(i => !i.Separator))
                {
                    string t = StripPrefix(item.Text);
                    Gdi32.DrawExtTextOut(dc, mx, top + 2, 0, 0, t, 0);
                    mx += Gdi32.MeasureText(dc, t).cx + 16;
                }
            }
        }
        CopySurface(w, x + ins.l, y + ins.t);
    }

    /// <summary>Copies a window's client surface (and, unless DirectDraw covers them, its children) row by row.</summary>
    static void CopySurface(Window w, int ox, int oy)
    {
        var canvas = _canvas!;
        var dst = canvas.Pixels!;
        var src = w.Surface;
        var px = src.EnsurePixels();
        int x0 = Math.Max(0, -ox), x1 = Math.Min(src.Width, canvas.Width - ox);
        if (x1 > x0)
        {
            for (int y = Math.Max(0, -oy); y < src.Height && oy + y < canvas.Height; y++)
            {
                Array.Copy(px, y * src.Width + x0, dst, (oy + y) * canvas.Width + ox + x0, x1 - x0);
            }
        }

        if (w.ExclusiveFullscreen)
        {
            return; // DirectDraw's fullscreen picture covers the child windows
        }

        foreach (var c in Enumerable.Reverse(w.Children))
        {
            if (!c.Visible)
            {
                continue;
            }

            var ci = c.Insets;
            if (ci.l > 0 || ci.t > 0)
            {
                FillRectCore(_canvasDc, new(ox + c.X, oy + c.Y, ox + c.X + c.Width, oy + c.Y + c.Height), SysColorBrush(COLOR_BTNSHADOW));
            }

            CopySurface(c, ox + c.X + ci.l, oy + c.Y + ci.t);
        }
    }

    // ------------------------------------------------------------------ presenting

    static long _lastPresent;
    static int _frameX;
    static int _frameY;

    /// <summary>Presents the screen to the host window (at most every 16 ms unless forced).</summary>
    public static void PumpDisplay(bool force = false)
    {
        var display = E.Host.Display;
        if (!display.Available)
        {
            return;
        }

        long now = Environment.TickCount64;
        if (!force && now - _lastPresent < 16)
        {
            return;
        }

        _lastPresent = now;
        var frame = ComposeScreen();
        if (frame == null)
        {
            return;
        }

        var (bmp, x, y, title) = frame.Value;
        _frameX = x;
        _frameY = y;
        display.Present(bmp.Pixels, bmp.Width, bmp.Height, title);
        bool fullscreen = MainWindow()?.ExclusiveFullscreen == true;
        if (fullscreen != _fullscreen)
        {
            _fullscreen = fullscreen;
            display.SetFullscreen(fullscreen);
        }
    }

    static bool _fullscreen;
    static bool _relativeMouse;

    /// <summary>
    /// Relative mouse mode: a program that hides the cursor and moves it with SetCursorPos (to steer by mouse
    /// movement) gets the host's movements added to the cursor position instead of absolute positions.
    /// </summary>
    public static void UpdateMouseMode()
    {
        var ui = Ui;
        if (ui.CursorShow >= 0)
        {
            ui.CursorWarped = false;
        }

        bool relative = ui.CursorShow < 0 && ui.CursorWarped;
        if (relative == _relativeMouse)
        {
            return;
        }

        _relativeMouse = relative;
        Trace($"relative mouse mode {(relative ? "on" : "off")}");
        E.Host.Display.SetRelativeMouse(relative);
    }

    /// <summary>True while a host window can deliver input, so waiting for messages is not "idle forever".</summary>
    public static bool InteractiveDisplay => E.Host.Display.Available;

    // ------------------------------------------------------------------ screenshots

    /// <summary>Saves the main window (frame, caption, menu bar, client area, child windows) as a BMP file.</summary>
    public static void TakeScreenshot()
    {
        var ui = Ui;
        string? path = E.Options.ScreenshotPath;
        if (path == null || ui.ScreenshotTaken)
        {
            return;
        }

        var main = MainWindow();
        if (main == null)
        {
            return;
        }

        ui.ScreenshotTaken = true;
        foreach (var w in Tree(main).Where(w => w.NeedsPaint && ReallyVisible(w)).ToArray())
        {
            Send(w, WM_PAINT, 0, 0);
        }

        try
        {
            var frame = ComposeScreen();
            if (frame == null)
            {
                return;
            }

            WriteBmp(path, frame.Value.frame);
            E.Log($"sharp86: screenshot of \"{main.Text}\" saved to {path}");
        }
        catch (Exception ex)
        {
            E.Log($"sharp86: screenshot failed: {ex.Message}");
        }
    }

    static void WriteBmp(string path, Gdi32.GdiBitmap bmp)
    {
        int w = bmp.Width, h = bmp.Height, size = w * h * 4;
        using var fs = File.Create(path);
        using var bw = new BinaryWriter(fs);
        bw.Write((ushort)0x4D42);
        bw.Write(54 + size);
        bw.Write(0);
        bw.Write(54);
        bw.Write(40);
        bw.Write(w);
        bw.Write(-h);
        bw.Write((ushort)1);
        bw.Write((ushort)32);
        bw.Write(0);
        bw.Write(size);
        bw.Write(2835);
        bw.Write(2835);
        bw.Write(0);
        bw.Write(0);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                bw.Write(bmp.GetPixelBgra(x, y));
            }
        }
    }
}
