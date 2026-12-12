using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class DeleteDC
{
    public static bool Call(uint hdc)
    {
        var dc = GetDc(hdc);
        if (dc == null || dc.IsScreen) return false;
        Trace($"DeleteDC(0x{hdc:X})");
        return E.Handles.Close(hdc);
    }
}
