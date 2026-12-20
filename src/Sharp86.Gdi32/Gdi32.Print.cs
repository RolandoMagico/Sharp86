using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>gdi32.dll: printing and pixel formats.</content>
public static partial class Gdi32
{
    [Export]
    public static int AbortDoc(uint hdc) => GetDc(hdc) != null ? 1 : -1;

    [Export]
    public static int ChoosePixelFormat(uint hdc, uint ppfd) => GetDc(hdc) != null && ppfd != 0 ? 1 : 0;

    [Export]
    public static int DescribePixelFormat(uint hdc, int iPixelFormat, uint nBytes, uint ppfd)
    {
        if (GetDc(hdc) == null)
        {
            return 0;
        }

        if (ppfd != 0 && nBytes >= 40)
        {
            M.Fill(ppfd, 0, 40);
            M.Write16(ppfd + 0, 40);
            M.Write16(ppfd + 2, 1);
            M.Write32(ppfd + 4, 0x25); // PFD_DRAW_TO_WINDOW | PFD_SUPPORT_OPENGL | PFD_DOUBLEBUFFER
            M.Write8(ppfd + 8, 0);    // PFD_TYPE_RGBA
            M.Write8(ppfd + 9, 32);   // cColorBits
            M.Write8(ppfd + 10, 8);
            M.Write8(ppfd + 11, 16);
            M.Write8(ppfd + 12, 8);
            M.Write8(ppfd + 13, 8);
            M.Write8(ppfd + 14, 8);
            M.Write8(ppfd + 15, 0);
            M.Write8(ppfd + 16, 8);
            M.Write8(ppfd + 17, 24);
            M.Write8(ppfd + 23, 24);  // cDepthBits
            M.Write8(ppfd + 24, 8);   // cStencilBits
        }

        return 1;
    }

    [Export]
    public static int DrawEscape(uint hdc, int esc, int cbIn, uint lpszIn) => 0;

    [Export]
    public static int EndDoc(uint hdc) => GetDc(hdc) != null ? 1 : -1;

    [Export]
    public static int EndPage(uint hdc) => GetDc(hdc) != null ? 1 : -1;

    [Export]
    public static int Escape(uint hdc, int esc, int cIn, uint pvIn, uint pvOut) => 0;

    [Export]
    public static int ExtEscape(uint hdc, int esc, int cbIn, uint lpszIn, int cbOut, uint lpszOut) => 0;

    [Export]
    public static int GetPixelFormat(uint hdc) => GetDc(hdc)?.PixelFormat ?? 0;

    [Export]
    public static int SetAbortProc(uint hdc, uint proc) => GetDc(hdc) != null ? 1 : -1;

    [Export]
    public static bool SetPixelFormat(uint hdc, int format, uint ppfd)
    {
        var dc = GetDc(hdc);
        if (dc == null || format <= 0)
        {
            return false;
        }

        dc.PixelFormat = format;
        return true;
    }

    [Export]
    public static int StartDocA(uint hdc, uint lpdi) => GetDc(hdc) != null ? 1 : -1;

    [Export]
    public static int StartDocW(uint hdc, uint lpdi) => GetDc(hdc) != null ? 1 : -1;

    [Export]
    public static int StartPage(uint hdc) => GetDc(hdc) != null ? 1 : -1;

    [Export]
    public static bool SwapBuffers(uint hdc) => GetDc(hdc) != null;
}
