using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetWinMetaFileBits
{
    public static uint Call(uint hemf, uint cbData16, uint pData16, int iMapMode, uint hdcRef)
    {
        var emf = E.Handles.Get<GdiEnhMetaFile>(hemf);
        if (emf == null) return 0;
        if (pData16 == 0) return (uint)emf.Data.Length;
        int n = Math.Min((int)cbData16, emf.Data.Length);
        M.Write(pData16, emf.Data.AsSpan(0, n));
        return (uint)n;
    }
}
