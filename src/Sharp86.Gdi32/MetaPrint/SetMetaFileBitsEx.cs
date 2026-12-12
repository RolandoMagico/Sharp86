using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class SetMetaFileBitsEx
{
    public static uint Call(uint cbBuffer, uint lpData)
    {
        if (lpData == 0 || cbBuffer == 0) return 0;
        var mf = new GdiMetaFile { Data = M.ReadBytes(lpData, (int)cbBuffer) };
        mf.Handle = E.Handles.Add(mf);
        return mf.Handle;
    }
}
