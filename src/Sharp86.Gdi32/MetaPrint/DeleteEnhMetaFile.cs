using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class DeleteEnhMetaFile
{
    public static bool Call(uint hemf) => E.Handles.Get<GdiEnhMetaFile>(hemf) != null && E.Handles.Close(hemf);
}
