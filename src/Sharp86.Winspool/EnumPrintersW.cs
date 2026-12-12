using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Winspool;

/// <summary>Lists the installed printers (none).</summary>
[Dll("winspool.drv")]
public static class EnumPrintersW
{
    public static bool Call(uint flags, uint name, uint level, uint buf, uint size, uint pNeeded, uint pReturned)
    {
        if (pNeeded != 0) M.Write32(pNeeded, 0);
        if (pReturned != 0) M.Write32(pReturned, 0);
        return true;
    }
}
