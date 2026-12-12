using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Converts dialog units into pixels.</summary>
[Dll("user32.dll")]
public static class MapDialogRect
{
    public static bool Call(uint hDlg, uint rect)
    {
        var r = G.ReadRect(rect);
        G.WriteRect(rect, new(r.Left * DlgBaseX / 4, r.Top * DlgBaseY / 8, r.Right * DlgBaseX / 4, r.Bottom * DlgBaseY / 8));
        return true;
    }
}
