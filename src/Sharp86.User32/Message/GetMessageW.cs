using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Waits for the next message. When nothing can produce one any more (no user input exists headless), the main window is closed with WM_CLOSE so that the program can end normally.</summary>
[Dll("user32.dll")]
public static class GetMessageW
{
    public static int Call(uint pMsg, uint hwnd, uint min, uint max)
    {
        var m = WaitMessageCore(hwnd, min, max);
        WriteMsg(pMsg, m);
    GetMessageHook(pMsg, true);
    if (m.Message != WM_QUIT) m = ReadMsg(pMsg);
        return m.Message == WM_QUIT ? 0 : 1;
    }
}
