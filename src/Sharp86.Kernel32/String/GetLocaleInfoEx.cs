using System.Globalization;
using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetLocaleInfoEx
{
    public static int Call(uint name, uint type, uint buf, int size) =>
        LocaleInfo(name == 0 ? DefaultLocale : Locales.ByName(M.ReadUtf16(name)) ?? DefaultLocale, type, buf, size, true);
}
