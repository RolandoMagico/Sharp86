using System.Globalization;
using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class IsValidCodePage
{
    public static bool Call(uint cp) => cp is 437 or 850 or 1250 or 1251 or 1252 or 20127 or 28591 or 65001 or 1200 or 932 or 936;
}
