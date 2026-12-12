using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetMetaFileBitsEx
{
    public static uint Call(uint hmf, uint cbBuffer, uint lpData)
    {
        var mf = E.Handles.Get<GdiMetaFile>(hmf);
        if (mf == null) return 0;
        if (lpData == 0) return (uint)mf.Data.Length;
        int n = Math.Min((int)cbBuffer, mf.Data.Length);
        M.Write(lpData, mf.Data.AsSpan(0, n));
        return (uint)n;
    }
}
