using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Creates an accelerator table.</summary>
[Dll("user32.dll")]
public static class CreateAcceleratorTableA
{
    public static uint Call(uint entries, int count)
    {
        var t = new AcceleratorTable();
        for (int i = 0; i < count; i++)
        {
            uint p = entries + (uint)i * 6; // ACCEL: fVirt (BYTE), key (WORD), cmd (WORD)
            t.Entries.Add((M.Read8(p), M.Read16(p + 2), M.Read16(p + 4)));
        }
        return E.Handles.Add(t);
    }
}
