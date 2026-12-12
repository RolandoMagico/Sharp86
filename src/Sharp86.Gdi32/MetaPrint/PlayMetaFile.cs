using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class PlayMetaFile
{
    public static bool Call(uint hdc, uint hmf) => GetDc(hdc) != null && E.Handles.Get<GdiMetaFile>(hmf) != null;
}
