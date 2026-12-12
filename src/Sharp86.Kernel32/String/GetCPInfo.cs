using System.Globalization;
using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetCPInfo
{
    public static bool Call(uint cp, uint p)
    {
        M.Fill(p, 0, 20);
        M.Write32(p, cp == 65001 ? 4u : 1u);
        M.Write8(p + 4, (byte)'?');
        return true;
    }
}
