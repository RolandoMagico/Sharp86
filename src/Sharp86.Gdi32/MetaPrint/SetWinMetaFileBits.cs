using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class SetWinMetaFileBits
{
    public static uint Call(uint nSize, uint lpMeta16Data, uint hdcRef, uint lpMFP)
    {
        if (lpMeta16Data == 0 || nSize == 0) return 0;
        var emf = new GdiEnhMetaFile { Data = M.ReadBytes(lpMeta16Data, (int)nSize) };
        emf.Handle = E.Handles.Add(emf);
        return emf.Handle;
    }
}
