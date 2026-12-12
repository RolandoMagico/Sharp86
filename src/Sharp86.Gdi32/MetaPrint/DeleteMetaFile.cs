using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class DeleteMetaFile
{
    public static bool Call(uint hmf) => E.Handles.Get<GdiMetaFile>(hmf) != null && E.Handles.Close(hmf);
}
