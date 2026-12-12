using System.Globalization;
using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class lstrcpyA
{
    public static uint Call(uint d, uint s)
    {
        M.Write(d, M.ReadBytes(s, M.StrLen(s) + 1));
        return d;
    }
}
