using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class PlayEnhMetaFile
{
    public static bool Call(uint hdc, uint hemf, uint lprect) => GetDc(hdc) != null && E.Handles.Get<GdiEnhMetaFile>(hemf) != null;
}
