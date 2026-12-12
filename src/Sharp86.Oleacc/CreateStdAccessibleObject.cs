using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Oleacc;

/// <summary>Creates the default accessible object of a window (not available).</summary>
[Dll("oleacc.dll")]
public static class CreateStdAccessibleObject
{
    public static uint Call(uint hwnd, int objectId, uint iid, uint ppv)
    {
        if (ppv != 0) M.Write32(ppv, 0);
        return 0x80004001; // E_NOTIMPL
    }
}
