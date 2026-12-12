using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns information about an icon (it has no bitmaps headless).</summary>
[Dll("user32.dll")]
public static class GetIconInfo
{
    public static bool Call(uint icon, uint info)
    {
        // ICONINFO: fIcon, xHotspot, yHotspot, hbmMask, hbmColor
        M.Fill(info, 0, 20);
        M.Write32(info, E.Handles.Get(icon) is IconObject { Cursor: true } ? 0u : 1u);
        return true;
    }
}
