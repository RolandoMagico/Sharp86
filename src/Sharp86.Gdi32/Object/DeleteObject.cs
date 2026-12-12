using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class DeleteObject
{
    public static bool Call(uint h)
    {
        var obj = GetObj(h);
        if (obj == null) return false;
        if (obj.IsStock) return true; // Stock objects cannot be deleted, return TRUE per Win32 spec
        obj.OnDelete();
        return E.Handles.Close(h);
    }
}
