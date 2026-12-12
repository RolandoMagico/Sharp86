using System.Globalization;
using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetCPInfoExA
{
    public static bool Call(uint cp, uint flags, uint p)
    {
        GetCPInfo.Call(cp, p);
        M.Write16(p + 20, '?');
        M.Write32(p + 24, cp == 0 ? 1252 : cp);
        return true;
    }
}
