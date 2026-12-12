using System.Globalization;
using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class SetThreadLocale
{
    public static bool Call(uint lcid)
    {
        var l = Locales.ByLcid(lcid);
        if (l == null) { E.LastError = 87; return false; } // ERROR_INVALID_PARAMETER
        ThreadLocale = l.Lcid;
        return true;
    }
}
