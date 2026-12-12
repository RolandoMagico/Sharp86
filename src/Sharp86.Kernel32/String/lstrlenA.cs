using System.Globalization;
using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

// lstr*
[Dll("kernel32.dll")]
public static class lstrlenA
{
    public static int Call(uint p) => p == 0 ? 0 : M.StrLen(p);
}
