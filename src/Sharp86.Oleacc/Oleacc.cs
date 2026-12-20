using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>oleacc.dll (accessibility stubs).</summary>
[Dll("oleacc.dll")]
public static partial class Oleacc
{
    /// <summary>Returns the accessible object of a window (not available).</summary>
    [Export]
    public static uint AccessibleObjectFromWindow(uint hwnd, uint objectId, uint iid, uint ppv)
    {
        if (ppv != 0)
        {
            M.Write32(ppv, 0);
        }

        return 0x80004001;
    }

    /// <summary>Creates the default accessible object of a window (not available).</summary>
    [Export]
    public static uint CreateStdAccessibleObject(uint hwnd, int objectId, uint iid, uint ppv)
    {
        if (ppv != 0)
        {
            M.Write32(ppv, 0);
        }

        return 0x80004001; // E_NOTIMPL
    }

    /// <summary>Returns an accessible object to a client (there are no clients).</summary>
    [Export]
    public static uint LresultFromObject(uint iid, uint wParam, uint unk) => 0x80004001;
}
