using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class CombineTransform
{
    public static bool Call(uint pOut, uint p1, uint p2)
    {
        if (pOut == 0 || p1 == 0 || p2 == 0) return false;
        float F(uint b, uint off) => BitConverter.UInt32BitsToSingle(M.Read32(b + off));
        float a11 = F(p1, 0), a12 = F(p1, 4), a21 = F(p1, 8), a22 = F(p1, 12), adx = F(p1, 16), ady = F(p1, 20);
        float b11 = F(p2, 0), b12 = F(p2, 4), b21 = F(p2, 8), b22 = F(p2, 12), bdx = F(p2, 16), bdy = F(p2, 20);
        void Wf(uint off, float v) => M.Write32(pOut + off, BitConverter.SingleToUInt32Bits(v));
        Wf(0, a11 * b11 + a12 * b21);
        Wf(4, a11 * b12 + a12 * b22);
        Wf(8, a21 * b11 + a22 * b21);
        Wf(12, a21 * b12 + a22 * b22);
        Wf(16, adx * b11 + ady * b21 + bdx);
        Wf(20, adx * b12 + ady * b22 + bdy);
        return true;
    }
}
