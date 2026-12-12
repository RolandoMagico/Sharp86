using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class CloseEnhMetaFile
{
    public static uint Call(uint hdc)
    {
        var dc = GetDc(hdc);
        if (dc == null || !dc.IsEnhMeta) return 0;
        var bounds = dc.MetaBounds;
        E.Handles.Close(hdc);
        var emf = new GdiEnhMetaFile { Bounds = bounds, Data = new byte[88] };
        emf.Handle = E.Handles.Add(emf);
        return emf.Handle;
    }
}
