using System.Globalization;
using System.Text;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class setlocale
{
    public static uint Call(int cat, uint locale)
    {
        uint b = StaticBuf("locale", 32);
        E.WriteAnsiString(b, "C");
        if (locale == 0)
            return b;
        string l = A(locale);
        return l is "" or "C" or "POSIX" || l.StartsWith("English", StringComparison.OrdinalIgnoreCase) || l.StartsWith("en", StringComparison.OrdinalIgnoreCase) || l == ".1252" || l == ".ACP" || l == ".OCP" ? b : 0;
    }
}
