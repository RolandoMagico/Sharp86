using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetEnhMetaFileBits
{
    public static uint Call(uint hemf, uint nSize, uint lpData)
    {
        var emf = E.Handles.Get<GdiEnhMetaFile>(hemf);
        if (emf == null) return 0;
        if (lpData == 0) return (uint)emf.Data.Length;
        int n = Math.Min((int)nSize, emf.Data.Length);
        M.Write(lpData, emf.Data.AsSpan(0, n));
        return (uint)n;
    }
}
