using System.Globalization;
using System.Text;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _ftime64
{
    public static void Call(uint p)
    {
        var now = DateTimeOffset.UtcNow;
        M.Write64(p, (ulong)now.ToUnixTimeSeconds());
        M.Write16(p + 8, (ushort)now.Millisecond);
        M.Write16(p + 10, (ushort)(short)-TimeZoneInfo.Local.BaseUtcOffset.TotalMinutes);
        M.Write16(p + 12, 0);
    }
}
