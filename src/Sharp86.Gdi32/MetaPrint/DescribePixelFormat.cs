using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class DescribePixelFormat
{
    public static int Call(uint hdc, int iPixelFormat, uint nBytes, uint ppfd)
    {
        if (GetDc(hdc) == null) return 0;
        if (ppfd != 0 && nBytes >= 40)
        {
            M.Fill(ppfd, 0, 40);
            M.Write16(ppfd + 0, 40);
            M.Write16(ppfd + 2, 1);
            M.Write32(ppfd + 4, 0x25); // PFD_DRAW_TO_WINDOW | PFD_SUPPORT_OPENGL | PFD_DOUBLEBUFFER
            M.Write8(ppfd + 8, 0);    // PFD_TYPE_RGBA
            M.Write8(ppfd + 9, 32);   // cColorBits
            M.Write8(ppfd + 10, 8); M.Write8(ppfd + 11, 16);
            M.Write8(ppfd + 12, 8); M.Write8(ppfd + 13, 8);
            M.Write8(ppfd + 14, 8); M.Write8(ppfd + 15, 0);
            M.Write8(ppfd + 16, 8); M.Write8(ppfd + 17, 24);
            M.Write8(ppfd + 23, 24);  // cDepthBits
            M.Write8(ppfd + 24, 8);   // cStencilBits
        }
        return 1;
    }
}
