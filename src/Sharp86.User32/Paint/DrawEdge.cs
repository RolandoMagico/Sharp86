using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Draws a 3D edge (raised or sunken).</summary>
[Dll("user32.dll")]
public static class DrawEdge
{
    public static bool Call(uint hdc, uint rect, uint edge, uint flags)
    {
        var r = G.ReadRect(rect);
        bool raised = (edge & 0x5) != 0; // BDR_RAISEDOUTER | BDR_RAISEDINNER
        Frame3D(hdc, r, raised ? COLOR_BTNHIGHLIGHT : COLOR_BTNSHADOW, raised ? COLOR_3DDKSHADOW : COLOR_BTNHIGHLIGHT);
        if ((edge & 0xC) != 0 && (edge & 0x3) != 0)
            Frame3D(hdc, new(r.Left + 1, r.Top + 1, r.Right - 1, r.Bottom - 1), raised ? COLOR_BTNFACE : COLOR_3DDKSHADOW, raised ? COLOR_BTNSHADOW : COLOR_BTNFACE);
        if ((flags & 0x800) != 0) FillColor(hdc, new(r.Left + 2, r.Top + 2, r.Right - 2, r.Bottom - 2), COLOR_BTNFACE); // BF_MIDDLE
        if ((flags & 0x2000) != 0) G.WriteRect(rect, new(r.Left + 2, r.Top + 2, r.Right - 2, r.Bottom - 2));       // BF_ADJUST
        return true;
    }
}
