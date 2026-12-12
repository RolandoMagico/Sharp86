using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetWorldTransform
{
    public static bool Call(uint hdc, uint pXform)
    {
        var dc = GetDc(hdc);
        if (dc == null || pXform == 0) return false;
        void Wf(uint off, float v) => M.Write32(pXform + off, BitConverter.SingleToUInt32Bits(v));
        Wf(0, dc.S.M11); Wf(4, dc.S.M12); Wf(8, dc.S.M21); Wf(12, dc.S.M22); Wf(16, dc.S.Dx); Wf(20, dc.S.Dy);
        return true;
    }
}
