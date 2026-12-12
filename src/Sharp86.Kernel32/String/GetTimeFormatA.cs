using System.Globalization;
using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetTimeFormatA
{
    public static int Call(uint lcid, uint flags, uint st, uint fmt, uint buf, int size) => FormatOut(DateOrTime(LocaleFor(lcid), st, fmt == 0 ? ((flags & 2) != 0 ? LocaleFor(lcid).TimeFormat.Replace(":ss", "") : LocaleFor(lcid).TimeFormat) : A(fmt), false), buf, size, false);
}
