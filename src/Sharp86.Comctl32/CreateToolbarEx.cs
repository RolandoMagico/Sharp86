using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Comctl32.Comctl32Shared;

namespace Sharp86.Comctl32;

/// <summary>Creates a toolbar window.</summary>
[Dll("comctl32.dll")]
public static class CreateToolbarEx
{
    public static uint Call(uint parent, uint style, uint id, int bitmaps, uint hInst, uint bitmapId, uint buttons, int numButtons, int dxButton, int dyButton, int dxBitmap, int dyBitmap, uint structSize)
    {
        Initialize();
        uint cls = Sharp86.User32.User32Shared.AllocText("ToolbarWindow32", false);
        try { return Sharp86.User32.User32Shared.CreateWindowCore(0, cls, 0, style | 0x40000000, 0, 0, Sharp86.User32.User32Shared.Win(parent)?.ClientWidth ?? 640, 28, parent, id, hInst, 0, false); }
        finally { E.ProcessHeap.Free(cls); }
    }
}
