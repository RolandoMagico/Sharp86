using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class ModifyWorldTransform
{
    public static bool Call(uint hdc, uint pXform, uint mode)
    {
        var dc = GetDc(hdc);
        if (dc == null || dc.S.GraphicsMode != GM_ADVANCED) return false;
        if (mode == MWT_IDENTITY)
        {
            dc.S.M11 = 1f; dc.S.M12 = 0f; dc.S.M21 = 0f; dc.S.M22 = 1f; dc.S.Dx = 0f; dc.S.Dy = 0f;
            return true;
        }
        if (pXform == 0) return false;
        float F(uint off) => BitConverter.UInt32BitsToSingle(M.Read32(pXform + off));
        float a11 = F(0), a12 = F(4), a21 = F(8), a22 = F(12), adx = F(16), ady = F(20);
        if (mode == MWT_LEFTMULTIPLY)
        {
            float n11 = a11 * dc.S.M11 + a12 * dc.S.M21;
            float n12 = a11 * dc.S.M12 + a12 * dc.S.M22;
            float n21 = a21 * dc.S.M11 + a22 * dc.S.M21;
            float n22 = a21 * dc.S.M12 + a22 * dc.S.M22;
            float ndx = adx * dc.S.M11 + ady * dc.S.M21 + dc.S.Dx;
            float ndy = adx * dc.S.M12 + ady * dc.S.M22 + dc.S.Dy;
            dc.S.M11 = n11; dc.S.M12 = n12; dc.S.M21 = n21; dc.S.M22 = n22; dc.S.Dx = ndx; dc.S.Dy = ndy;
            return true;
        }
        if (mode == MWT_RIGHTMULTIPLY)
        {
            float n11 = dc.S.M11 * a11 + dc.S.M12 * a21;
            float n12 = dc.S.M11 * a12 + dc.S.M12 * a22;
            float n21 = dc.S.M21 * a11 + dc.S.M22 * a21;
            float n22 = dc.S.M21 * a12 + dc.S.M22 * a22;
            float ndx = dc.S.Dx * a11 + dc.S.Dy * a21 + adx;
            float ndy = dc.S.Dx * a12 + dc.S.Dy * a22 + ady;
            dc.S.M11 = n11; dc.S.M12 = n12; dc.S.M21 = n21; dc.S.M22 = n22; dc.S.Dx = ndx; dc.S.Dy = ndy;
            return true;
        }
        return false;
    }
}
