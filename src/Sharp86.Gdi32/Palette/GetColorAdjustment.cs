using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetColorAdjustment
{
    public static bool Call(uint hdc, uint pca)
    {
        if (pca == 0) return false;
        M.Fill(pca, 0, 24);
        M.Write16(pca, 24);        // caSize
        M.Write16(pca + 4, 10000); // caIlluminantIndex / default
        M.Write16(pca + 6, 10000);
        M.Write16(pca + 8, 10000);
        M.Write16(pca + 10, 10000);
        return true;
    }
}
