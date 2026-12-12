using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class CloseMetaFile
{
    public static uint Call(uint hdc)
    {
        var dc = GetDc(hdc);
        if (dc == null || !dc.IsMeta) return 0;
        E.Handles.Close(hdc);
        var mf = new GdiMetaFile { Data = new byte[18] };
        mf.Handle = E.Handles.Add(mf);
        return mf.Handle;
    }
}
