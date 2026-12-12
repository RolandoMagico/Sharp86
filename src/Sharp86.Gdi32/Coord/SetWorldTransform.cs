using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class SetWorldTransform
{
    public static bool Call(uint hdc, uint pXform)
    {
        var dc = GetDc(hdc);
        if (dc == null || pXform == 0 || dc.S.GraphicsMode != GM_ADVANCED) return false;
        float F(uint off) => BitConverter.UInt32BitsToSingle(M.Read32(pXform + off));
        float m11 = F(0), m12 = F(4), m21 = F(8), m22 = F(12), dx = F(16), dy = F(20);
        if (Math.Abs(m11 * m22 - m12 * m21) < 1e-12f) return false;
        dc.S.M11 = m11; dc.S.M12 = m12; dc.S.M21 = m21; dc.S.M22 = m22; dc.S.Dx = dx; dc.S.Dy = dy;
        return true;
    }
}
