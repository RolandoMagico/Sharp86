using System.Globalization;
using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class LCMapStringW
{
    public static int Call(uint lcid, uint flags, uint src, int len, uint dst, int dstLen) => LCMapW(flags, src, len, dst, dstLen);
}
