using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class CreateCompatibleDC
{
    public static uint Call(uint hdc)
    {
        if (hdc != 0 && GetDc(hdc) == null) return 0;
        var dc = new GdiDc { IsMemory = true };
        State.InitDcDefaults(dc, State.DefaultMonoBitmap);
        dc.Handle = E.Handles.Add(dc);
        Trace($"CreateCompatibleDC(0x{hdc:X}) -> 0x{dc.Handle:X}");
        return dc.Handle;
    }
}
