using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class CreatePalette
{
    public static uint Call(uint pLogPal)
    {
        if (pLogPal == 0) return 0;
        int n = M.Read16(pLogPal + 2);
        var entries = new uint[n];
        for (int i = 0; i < n; i++)
            entries[i] = M.Read32(pLogPal + 4 + (uint)i * 4) & 0x00FFFFFFu;
        var pal = new GdiPalette { Entries = entries };
        pal.Handle = E.Handles.Add(pal);
        return pal.Handle;
    }
}
