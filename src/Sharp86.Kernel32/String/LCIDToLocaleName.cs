using System.Globalization;
using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class LCIDToLocaleName
{
    public static int Call(uint lcid, uint buf, int size, uint flags)
    {
        string n = LocaleFor(lcid).Name;
        if (buf == 0 || size == 0)
            return n.Length + 1;
        if (size < n.Length + 1)
            return 0;
        M.WriteUtf16(buf, n);
        return n.Length + 1;
    }
}
