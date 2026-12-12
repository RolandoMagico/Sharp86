using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class CreateHalftonePalette
{
    public static uint Call(uint hdc)
    {
        var entries = new uint[256];
        int idx = 0;
        for (int r = 0; r < 6; r++)
            for (int g = 0; g < 6; g++)
                for (int b = 0; b < 6; b++)
                    entries[idx++] = (uint)((r * 51) | ((g * 51) << 8) | ((b * 51) << 16));
        while (idx < 256) entries[idx++] = 0xFFFFFF;
        var pal = new GdiPalette { Entries = entries };
        pal.Handle = E.Handles.Add(pal);
        return pal.Handle;
    }
}
