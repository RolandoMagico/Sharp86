using System.Globalization;
using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetUserDefaultLocaleName
{
    public static int Call(uint buf, int size)
    {
        string n = DefaultLocale.Name;
        if (size < n.Length + 1)
            return 0;
        M.WriteUtf16(buf, n);
        return n.Length + 1;
    }
}
