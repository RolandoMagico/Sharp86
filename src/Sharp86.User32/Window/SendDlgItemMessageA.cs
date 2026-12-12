using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Sends a message to a dialog control.</summary>
[Dll("user32.dll")]
public static class SendDlgItemMessageA
{
    public static uint Call(uint hDlg, int id, uint msg, uint wp, uint lp) => Win(hDlg)?.Children.FirstOrDefault(c => (int)c.Id == id) is { } c ? Send(c, msg, wp, lp, false) : 0;
}
