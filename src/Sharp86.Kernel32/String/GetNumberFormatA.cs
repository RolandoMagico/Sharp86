using System.Globalization;
using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetNumberFormatA
{
    public static int Call(uint lcid, uint flags, uint value, uint fmt, uint buf, int size) => FormatOut(A(value), buf, size, false);
}
