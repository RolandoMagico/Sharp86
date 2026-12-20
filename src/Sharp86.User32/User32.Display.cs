using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>
/// user32.dll: connection to the host display: the visible windows are composed into one frame
/// (like the screen would show them) and presented at up to 60 frames per second.
/// </content>
public static partial class User32
{
    private static Gdi32.GdiBitmap? canvas;
    private static uint canvasDc;

    private static long lastPresent;
    private static bool iconSet;        // the icon of the EXE was passed to the host
    private static int frameX;
    private static int frameY;

    private static bool fullscreen;
    private static bool relativeMouse;

    /// <summary>Gets a value indicating whether a host window can deliver input, so waiting for messages is not "idle forever".</summary>
    public static bool InteractiveDisplay => E.Host.Display.Available;

    // ------------------------------------------------------------------ presenting

    /// <summary>The window the frame is built around: the first visible top-level window without owner.</summary>
    public static Window? MainWindow() =>
        Ui.TopLevel.FirstOrDefault(t => t.Visible && t.Owner == 0) ?? Ui.TopLevel.FirstOrDefault(t => t.Visible);

    /// <summary>
    /// Composes what the screen shows in the area of the main window: all visible top-level windows that overlap it,
    /// bottom to top (so dialogs appear over their owner), each with frame, caption, menu bar, client area and children.
    /// Returns the frame and the screen position of its top-left pixel.
    /// </summary>
    public static (Gdi32.GdiBitmap Frame, int X, int Y, string Title)? ComposeScreen()
    {
        var main = MainWindow();
        if (main == null)
        {
            return null;
        }

        RaiseBeforeScreenshot(); // e.g. DirectDraw copies its primary surface into the window
        var (mx, my) = WindowOrigin(main);
        int w = Math.Max(1, main.Width), h = Math.Max(1, main.Height);
        if (canvas == null || canvas.Width != w || canvas.Height != h)
        {
            if (canvasDc != 0)
            {
                E.Handles.Close(canvasDc);
                canvasDc = 0;
            }

            if (canvas != null)
            {
                E.Handles.Close(canvas.Handle);
            }

            canvas = new Gdi32.GdiBitmap { Width = w, Height = h, BitsPerPixel = 32, IsStock = true };
            canvas.Handle = E.Handles.Add(canvas);
            var dc = new Gdi32.GdiDc();
            Gdi32.State.InitDcDefaults(dc, canvas);
            dc.Handle = canvasDc = E.Handles.Add(dc);
        }

        // a DirectDraw fullscreen window covers the whole frame; otherwise start with a black screen
        if (!main.ExclusiveFullscreen || main.Insets.L != 0 || main.Insets.T != 0)
        {
            Array.Fill(canvas.EnsurePixels(), 0xFF000000u);
        }
        else
        {
            canvas.EnsurePixels();
        }

        foreach (var t in Enumerable.Reverse(Ui.TopLevel).ToArray())
        {
            if (!t.Visible)
            {
                continue;
            }

            var (tx, ty) = WindowOrigin(t);
            if (tx >= mx + w || ty >= my + h || tx + t.Width <= mx || ty + t.Height <= my)
            {
                continue;
            }

            DrawWindowFrame(t, tx - mx, ty - my);
        }

        return (canvas, mx, my, main.Text);
    }

    /// <summary>Presents the screen to the host window (at most every 16 ms unless forced).</summary>
    public static void PumpDisplay(bool force = false)
    {
        var display = E.Host.Display;
        if (!display.Available)
        {
            return;
        }

        long now = Environment.TickCount64;
        if (!force && now - lastPresent < 16)
        {
            return;
        }

        lastPresent = now;
        var frame = ComposeScreen();
        if (frame == null)
        {
            return;
        }

        var (bmp, x, y, title) = frame.Value;
        frameX = x;
        frameY = y;
        if (!iconSet)
        {
            iconSet = true;
            if (ProgramIcon() is var (pixels, width, height))
            {
                display.SetIcon(pixels, width, height);
            }
        }

        display.Present(bmp.Pixels, bmp.Width, bmp.Height, title);
        bool fullscreen = MainWindow()?.ExclusiveFullscreen == true;
        if (fullscreen != User32.fullscreen)
        {
            User32.fullscreen = fullscreen;
            display.SetFullscreen(fullscreen);
        }
    }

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
        if (relative == relativeMouse)
        {
            return;
        }

        relativeMouse = relative;
        Trace($"relative mouse mode {(relative ? "on" : "off")}");
        E.Host.Display.SetRelativeMouse(relative);
    }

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

            WriteBmp(path, frame.Value.Frame);
            E.Log($"sharp86: screenshot of \"{main.Text}\" saved to {path}");
        }
        catch (Exception ex)
        {
            E.Log($"sharp86: screenshot failed: {ex.Message}");
        }
    }

    // ------------------------------------------------------------------ private helpers

    /// <summary>Draws a top-level window (non-client area and contents) into the canvas at (x, y).</summary>
    private static void DrawWindowFrame(Window w, int x, int y)
    {
        var dc = Gdi32.GetDc(canvasDc)!;
        var ins = w.Insets;
        bool caption = (w.Style & WS_CAPTION) == WS_CAPTION;
        if (ins.L > 0 || ins.T > 0)
        {
            FillColor(canvasDc, new(x, y, x + w.Width, y + w.Height), COLOR_ACTIVEBORDER);
            if (caption)
            {
                bool active = Ui.Active == w.Handle;
                FillColor(canvasDc, new(x, y, x + w.Width, y + ins.L + 23), active ? COLOR_ACTIVECAPTION : 3);
                dc.S.BkMode = Gdi32.TRANSPARENT;
                dc.S.TextColor = SysColors[COLOR_CAPTIONTEXT];
                Gdi32.DrawExtTextOut(dc, x + ins.L + 6, y + ins.L + 3, 0, 0, w.Text, 0);
            }

            if (w.Menu != 0 && !w.IsChildWindow && E.Handles.Get(w.Menu) is MenuObject menu)
            {
                int top = y + ins.T - 20;
                FillColor(canvasDc, new(x + ins.L, top, x + w.Width - ins.R, y + ins.T), COLOR_MENU);
                dc.S.BkMode = Gdi32.TRANSPARENT;
                dc.S.TextColor = 0;
                int mx = x + ins.L + 8;
                foreach (var item in menu.Items.Where(i => !i.Separator))
                {
                    string t = StripPrefix(item.Text);
                    Gdi32.DrawExtTextOut(dc, mx, top + 2, 0, 0, t, 0);
                    mx += Gdi32.MeasureText(dc, t).Cx + 16;
                }
            }
        }

        CopySurface(w, x + ins.L, y + ins.T);
    }

    /// <summary>Copies a window's client surface (and, unless DirectDraw covers them, its children) row by row.</summary>
    private static void CopySurface(Window w, int ox, int oy)
    {
        var canvas = User32.canvas!;
        var dst = canvas.Pixels!;
        var src = w.Surface;
        var px = src.EnsurePixels();
        int x0 = Math.Max(0, -ox), x1 = Math.Min(src.Width, canvas.Width - ox);
        if (x1 > x0)
        {
            for (int y = Math.Max(0, -oy); y < src.Height && oy + y < canvas.Height; y++)
            {
                Array.Copy(px, (y * src.Width) + x0, dst, ((oy + y) * canvas.Width) + ox + x0, x1 - x0);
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
            if (ci.L > 0 || ci.T > 0)
            {
                FillRectCore(canvasDc, new(ox + c.X, oy + c.Y, ox + c.X + c.Width, oy + c.Y + c.Height), SysColorBrush(COLOR_BTNSHADOW));
            }

            CopySurface(c, ox + c.X + ci.L, oy + c.Y + ci.T);
        }
    }

    private static void WriteBmp(string path, Gdi32.GdiBitmap bmp)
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
