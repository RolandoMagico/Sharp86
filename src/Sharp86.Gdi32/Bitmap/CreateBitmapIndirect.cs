using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class CreateBitmapIndirect
{
    public static uint Call(uint pbm)
    {
        if (pbm == 0) return 0;
        int w = (int)M.Read32(pbm + 4);
        int h = (int)M.Read32(pbm + 8);
        ushort planes = M.Read16(pbm + 16);
        ushort bpp = M.Read16(pbm + 18);
        uint bits = M.Read32(pbm + 20);
        return CreateBitmap.Call(w, h, planes, bpp, bits);
    }
}
