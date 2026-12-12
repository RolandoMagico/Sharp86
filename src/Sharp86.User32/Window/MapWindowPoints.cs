using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Converts points between the client coordinates of two windows.</summary>
[Dll("user32.dll")]
public static class MapWindowPoints
{
    public static int Call(uint from, uint to, uint pts, uint count)
    {
        var (fx, fy) = Win(from) is { } f ? ClientOrigin(f) : (0, 0);
        var (tx, ty) = Win(to) is { } t ? ClientOrigin(t) : (0, 0);
        int dx = fx - tx, dy = fy - ty;
        for (uint i = 0; i < count * 2; i += 2)
        {
            M.Write32(pts + i * 4, (uint)((int)M.Read32(pts + i * 4) + dx));
            M.Write32(pts + i * 4 + 4, (uint)((int)M.Read32(pts + i * 4 + 4) + dy));
        }
        E.LastError = 0;
        return (dx & 0xFFFF) | (dy << 16);
    }
}
