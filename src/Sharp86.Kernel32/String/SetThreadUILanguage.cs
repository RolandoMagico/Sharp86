using System.Globalization;
using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class SetThreadUILanguage
{
    public static uint Call(uint lang)
    {
        if (lang != 0 && Locales.ByLcid(lang) is { } l) ThreadUILanguage = l.Lcid;
        return ThreadUILanguage;
    }
}
