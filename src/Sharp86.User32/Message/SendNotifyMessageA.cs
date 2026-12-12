using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Sends a message without waiting for the result.</summary>
[Dll("user32.dll")]
public static class SendNotifyMessageA
{
    public static bool Call(uint hwnd, uint msg, uint wp, uint lp)
    {
        SendTo(hwnd, msg, wp, lp, false);
        return true;
    }
}
