using System.Globalization;
using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class lstrcpynW
{
    public static uint Call(uint d, uint s, int n)
    {
        if (n <= 0)
            return d;
        string str = U(s);
        if (str.Length > n - 1)
            str = str[..(n - 1)];
        M.WriteUtf16(d, str);
        return d;
    }
}
