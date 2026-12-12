using System.Globalization;
using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class LocaleNameToLCID
{
    public static uint Call(uint name, uint flags)
    {
        if (name == 0) return DefaultLcid; // LOCALE_NAME_USER_DEFAULT
        string n = M.ReadUtf16(name);
        if (n == "") return 0x7F; // LOCALE_INVARIANT
        if (n == "!x-sys-default-locale") return DefaultLcid;
        var l = Locales.ByName(n);
        if (l == null || !l.Name.Equals(n, StringComparison.OrdinalIgnoreCase) && !l.LanguageCode.Equals(n, StringComparison.OrdinalIgnoreCase))
        {
            E.LastError = 87;
            return 0;
        }
        return l.Lcid;
    }
}
