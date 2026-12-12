using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Oleacc;

/// <summary>Returns the accessible object of a window (not available).</summary>
[Dll("oleacc.dll")]
public static class AccessibleObjectFromWindow
{
    public static uint Call(uint hwnd, uint objectId, uint iid, uint ppv)
    {
        if (ppv != 0) M.Write32(ppv, 0);
        return 0x80004001;
    }
}
