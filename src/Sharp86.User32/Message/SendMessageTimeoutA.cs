using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Sends a message (there is no other thread that could time out).</summary>
[Dll("user32.dll")]
public static class SendMessageTimeoutA
{
    public static uint Call(uint hwnd, uint msg, uint wp, uint lp, uint flags, uint timeout, uint pResult)
    {
        uint r = SendTo(hwnd, msg, wp, lp, false);
        if (pResult != 0) M.Write32(pResult, r);
        return 1;
    }
}
